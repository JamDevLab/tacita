using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>Settings dialog with multiple hotkeys, device selection, and custom sounds.</summary>
internal sealed class SettingsForm : Form
{
    private readonly ListBox _hotkeysList;
    private readonly TextBox _hotkeyInput;
    private readonly Label _hotkeyHint;
    private readonly Button _addHotkeyButton;
    private readonly Button _removeHotkeyButton;
    private readonly ComboBox _modeBox;
    private readonly Label _modeHint;
    private readonly CheckBox _enforceBox;
    private readonly CheckBox _soundBox;
    private readonly ComboBox _soundStyleBox;
    private readonly Button _previewButton;
    private readonly ComboBox _deviceBox;
    private readonly Button _browseMuteSound;
    private readonly Button _browseUnmuteSound;
    private readonly TextBox _muteSoundPath;
    private readonly TextBox _unmuteSoundPath;
    private readonly CheckBox _startupBox;
    private readonly FeedbackTone _preview = new();
    private readonly IReadOnlyList<(string Id, string Name)> _devices;

    private string _capturedHotkey = "";

    public SettingsForm(
        IReadOnlyList<string> hotkeys,
        string deviceId,
        string mode,
        bool enforceMute,
        bool playSound,
        string soundStyle,
        string customMuteSound,
        string customUnmuteSound,
        IReadOnlyList<(string Id, string Name)> devices,
        bool startWithWindows)
    {
        _devices = devices;

        Text = "Tacita settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(520, 580);
        AutoScaleMode = AutoScaleMode.Font;
        Icon = TrayIcons.App;

        int y = 20;
        const int labelX = 16;
        const int controlX = 160;
        const int controlWidth = 340;
        const int spacing = 34;

        // --- Hotkeys section ---
        var hotkeysLabel = new Label { Text = "Hotkeys", Location = new Point(labelX, y), AutoSize = true };
        y += 24;

        _hotkeysList = new ListBox
        {
            Location = new Point(controlX, y),
            Width = controlWidth - 80,
            Height = 80,
            SelectionMode = SelectionMode.One,
        };
        foreach (var hk in hotkeys)
        {
            _hotkeysList.Items.Add(hk);
        }

        _addHotkeyButton = new Button
        {
            Text = "Add",
            Location = new Point(controlX + controlWidth - 70, y),
            Size = new Size(70, 26),
        };
        _addHotkeyButton.Click += (_, _) => AddHotkey();

        _removeHotkeyButton = new Button
        {
            Text = "Remove",
            Location = new Point(controlX + controlWidth - 70, y + 30),
            Size = new Size(70, 26),
        };
        _removeHotkeyButton.Click += (_, _) => RemoveHotkey();

        y += 85;

        _hotkeyInput = new TextBox
        {
            Location = new Point(controlX, y),
            Width = controlWidth,
            ReadOnly = true,
            Text = "Click and press a key combination...",
        };
        _hotkeyInput.KeyDown += OnHotkeyKeyDown;
        _hotkeyInput.Enter += (_, _) =>
        {
            if (string.IsNullOrEmpty(_capturedHotkey))
            {
                _hotkeyInput.Text = "Press a key combination...";
            }
        };
        _hotkeyInput.Leave += (_, _) =>
        {
            if (string.IsNullOrEmpty(_capturedHotkey))
            {
                _hotkeyInput.Text = "Click and press a key combination...";
            }
        };

        _hotkeyHint = new Label
        {
            Location = new Point(controlX, y + 30),
            Size = new Size(controlWidth, 50),
            Text = "Single keys: F1-F24, numpad (0-9, /, *, -, +, .), Pause, ScrollLock, media keys.\nUse modifiers (Ctrl/Alt/Shift/Win) for letters, numbers, Space, etc.",
            ForeColor = SystemColors.GrayText,
        };

        y += 85;

        // --- Microphone selection ---
        var deviceLabel = new Label { Text = "Microphone", Location = new Point(labelX, y), AutoSize = true };
        _deviceBox = new ComboBox
        {
            Location = new Point(controlX, y - 2),
            Width = controlWidth,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _deviceBox.Items.Add("(System default)");
        foreach (var (id, name) in _devices)
        {
            _deviceBox.Items.Add(name);
        }
        int deviceIndex = 0;
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            for (int i = 0; i < _devices.Count; i++)
            {
                if (_devices[i].Id == deviceId)
                {
                    deviceIndex = i + 1;
                    break;
                }
            }
        }
        _deviceBox.SelectedIndex = deviceIndex;

        y += spacing;

        // --- Mode ---
        var modeLabel = new Label { Text = "Mode", Location = new Point(labelX, y), AutoSize = true };
        _modeBox = new ComboBox
        {
            Location = new Point(controlX, y - 2),
            Width = controlWidth,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _modeBox.Items.AddRange(new object[]
        {
            "Toggle mute on each press",
            "Push to talk (hold the key)",
        });
        _modeBox.SelectedIndex =
            string.Equals(mode, Settings.ModePushToTalk, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        _modeBox.SelectedIndexChanged += (_, _) => UpdateModeHint();

        _modeHint = new Label
        {
            Location = new Point(controlX, y + 24),
            Size = new Size(controlWidth, 32),
            ForeColor = SystemColors.GrayText,
        };

        y += 58;

        // --- Enforce mute ---
        _enforceBox = new CheckBox
        {
            Text = "Re-apply mute when another app unmutes the microphone",
            Location = new Point(labelX, y),
            AutoSize = true,
            Checked = enforceMute,
        };

        y += 28;

        // --- Sound ---
        _soundBox = new CheckBox
        {
            Text = "Play a sound on mute and unmute",
            Location = new Point(labelX, y),
            AutoSize = true,
            Checked = playSound,
        };
        _soundBox.CheckedChanged += (_, _) => UpdateSoundControls();

        y += 28;

        var soundStyleLabel = new Label { Text = "Style", Location = new Point(36, y), AutoSize = true };
        _soundStyleBox = new ComboBox
        {
            Location = new Point(controlX, y - 2),
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        foreach (var entry in FeedbackTone.Styles)
        {
            _soundStyleBox.Items.Add(entry.Label);
        }
        var selectedStyle = FeedbackTone.Normalize(soundStyle);
        for (var i = 0; i < FeedbackTone.Styles.Length; i++)
        {
            if (FeedbackTone.Styles[i].Id == selectedStyle)
            {
                _soundStyleBox.SelectedIndex = i;
                break;
            }
        }
        if (_soundStyleBox.SelectedIndex < 0)
        {
            _soundStyleBox.SelectedIndex = 0;
        }

        _previewButton = new Button
        {
            Text = "Preview",
            Location = new Point(390, y - 2),
            Size = new Size(100, 26),
        };
        _previewButton.Click += (_, _) => _preview.PlayUnmuted(SoundStyle);

        y += 34;

        // --- Custom mute sound ---
        var muteSoundLabel = new Label { Text = "Mute sound (.wav)", Location = new Point(36, y), AutoSize = true };
        _muteSoundPath = new TextBox
        {
            Location = new Point(controlX, y - 2),
            Width = controlWidth - 80,
            ReadOnly = true,
            Text = customMuteSound,
        };
        _browseMuteSound = new Button
        {
            Text = "Browse...",
            Location = new Point(controlX + controlWidth - 70, y - 2),
            Size = new Size(70, 26),
        };
        _browseMuteSound.Click += (_, _) => BrowseSoundFile(_muteSoundPath, "mute");

        y += 34;

        // --- Custom unmute sound ---
        var unmuteSoundLabel = new Label { Text = "Unmute sound (.wav)", Location = new Point(36, y), AutoSize = true };
        _unmuteSoundPath = new TextBox
        {
            Location = new Point(controlX, y - 2),
            Width = controlWidth - 80,
            ReadOnly = true,
            Text = customUnmuteSound,
        };
        _browseUnmuteSound = new Button
        {
            Text = "Browse...",
            Location = new Point(controlX + controlWidth - 70, y - 2),
            Size = new Size(70, 26),
        };
        _browseUnmuteSound.Click += (_, _) => BrowseSoundFile(_unmuteSoundPath, "unmute");

        y += 38;

        // --- Start with Windows ---
        _startupBox = new CheckBox
        {
            Text = "Start with Windows",
            Location = new Point(labelX, y),
            AutoSize = true,
            Checked = startWithWindows,
        };

        y += 38;

        // --- OK / Cancel ---
        var ok = new Button
        {
            Text = "OK",
            Location = new Point(330, y),
            Size = new Size(80, 28),
        };
        ok.Click += (_, _) => ValidateAndClose();

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(420, y),
            Size = new Size(80, 28),
        };

        Controls.AddRange(new Control[]
        {
            hotkeysLabel,
            _hotkeysList,
            _addHotkeyButton,
            _removeHotkeyButton,
            _hotkeyInput,
            _hotkeyHint,
            deviceLabel,
            _deviceBox,
            modeLabel,
            _modeBox,
            _modeHint,
            _enforceBox,
            _soundBox,
            soundStyleLabel,
            _soundStyleBox,
            _previewButton,
            muteSoundLabel,
            _muteSoundPath,
            _browseMuteSound,
            unmuteSoundLabel,
            _unmuteSoundPath,
            _browseUnmuteSound,
            _startupBox,
            ok,
            cancel,
        });

        AcceptButton = ok;
        CancelButton = cancel;

        UpdateModeHint();
        UpdateSoundControls();
        UpdateHotkeyButtons();
    }

    public IReadOnlyList<string> Hotkeys
    {
        get
        {
            var list = new List<string>();
            foreach (var item in _hotkeysList.Items)
            {
                list.Add(item.ToString()!);
            }
            return list;
        }
    }

    public string DeviceId
    {
        get
        {
            if (_deviceBox.SelectedIndex <= 0)
            {
                return string.Empty;
            }
            return _devices[_deviceBox.SelectedIndex - 1].Id;
        }
    }

    public string Mode => _modeBox.SelectedIndex == 1 ? Settings.ModePushToTalk : Settings.ModeToggle;

    public bool EnforceMute => _enforceBox.Checked;

    public bool PlaySound => _soundBox.Checked;

    public string SoundStyle =>
        _soundStyleBox.SelectedIndex >= 0 &&
        _soundStyleBox.SelectedIndex < FeedbackTone.Styles.Length
            ? FeedbackTone.Styles[_soundStyleBox.SelectedIndex].Id
            : FeedbackTone.StyleTone;

    public string CustomMuteSound => _muteSoundPath.Text;

    public string CustomUnmuteSound => _unmuteSoundPath.Text;

    public bool StartWithWindows => _startupBox.Checked;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _preview.Dispose();
        }
        base.Dispose(disposing);
    }

    private void UpdateModeHint()
    {
        _modeHint.Text = Mode == Settings.ModePushToTalk
            ? "The microphone is muted while idle and opens only while the hotkey is held."
            : "Each press flips the microphone between muted and open.";
    }

    private void UpdateSoundControls()
    {
        var enabled = _soundBox.Checked;
        _soundStyleBox.Enabled = enabled;
        _previewButton.Enabled = enabled;
        _muteSoundPath.Enabled = enabled;
        _browseMuteSound.Enabled = enabled;
        _unmuteSoundPath.Enabled = enabled;
        _browseUnmuteSound.Enabled = enabled;
    }

    private void UpdateHotkeyButtons()
    {
        _removeHotkeyButton.Enabled = _hotkeysList.SelectedIndex >= 0;
    }

    private void AddHotkey()
    {
        string text = _capturedHotkey;
        if (string.IsNullOrWhiteSpace(text))
        {
            _hotkeyHint.Text = "Please press a key combination first.";
            _hotkeyHint.ForeColor = Color.Firebrick;
            return;
        }

        if (HotkeyBinding.TryParse(text, out var binding, out var error) && binding.IsValid)
        {
            _hotkeysList.Items.Add(text);
            _capturedHotkey = "";
            _hotkeyInput.Text = "Click and press a key combination...";
            _hotkeyHint.Text = "Added. Press another key for more hotkeys, or OK to save.";
            _hotkeyHint.ForeColor = SystemColors.GrayText;
            UpdateHotkeyButtons();
        }
        else
        {
            _hotkeyHint.Text = error;
            _hotkeyHint.ForeColor = Color.Firebrick;
        }
    }

    private void RemoveHotkey()
    {
        if (_hotkeysList.SelectedIndex >= 0)
        {
            _hotkeysList.Items.RemoveAt(_hotkeysList.SelectedIndex);
            UpdateHotkeyButtons();
        }
    }

    private void ValidateAndClose()
    {
        if (_hotkeysList.Items.Count == 0)
        {
            _hotkeyHint.Text = "At least one hotkey is required. Press a key combination and click Add.";
            _hotkeyHint.ForeColor = Color.Firebrick;
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void BrowseSoundFile(TextBox textBox, string type)
    {
        using var dialog = new OpenFileDialog
        {
            Title = $"Select {type} sound",
            Filter = "WAV files (*.wav)|*.wav|All files (*.*)|*.*",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            textBox.Text = dialog.FileName;
        }
    }

    private void OnHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.Tab && e.Modifiers == Keys.None)
        {
            e.Handled = false;
            e.SuppressKeyPress = false;
            SelectNextControl(_hotkeyInput, forward: true, tabStopOnly: true, nested: true, wrap: true);
            return;
        }

        if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        if (IsModifierKey(e.KeyCode))
        {
            _hotkeyHint.Text = $"{DescribeModifiers(e)} ... press a real key.";
            _hotkeyHint.ForeColor = SystemColors.GrayText;
            return;
        }

        var modifiers = 0u;
        if (e.Control)
        {
            modifiers |= HotkeyBinding.ModCtrl;
        }
        if (e.Alt)
        {
            modifiers |= HotkeyBinding.ModAlt;
        }
        if (e.Shift)
        {
            modifiers |= HotkeyBinding.ModShift;
        }
        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C))
        {
            modifiers |= HotkeyBinding.ModWin;
        }

        var candidate = new HotkeyBinding(modifiers, (uint)e.KeyCode);
        if (!HotkeyBinding.Validate(candidate, out var error))
        {
            _hotkeyHint.Text = error;
            _hotkeyHint.ForeColor = Color.Firebrick;
            return;
        }

        _hotkeyInput.Text = candidate.ToString();
        _capturedHotkey = candidate.ToString();
        _hotkeyHint.Text = "Click 'Add' to add this hotkey, or press another key.";
        _hotkeyHint.ForeColor = SystemColors.GrayText;
    }

    private static bool IsModifierKey(Keys key) =>
        key is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
            or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
            or Keys.Menu or Keys.LMenu or Keys.RMenu
            or Keys.LWin or Keys.RWin;

    private static string DescribeModifiers(KeyEventArgs e)
    {
        var parts = new List<string>(4);
        if (e.Control) parts.Add("Ctrl");
        if (e.Alt) parts.Add("Alt");
        if (e.Shift) parts.Add("Shift");
        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C)) parts.Add("Win");
        return parts.Count == 0 ? "No modifier" : string.Join("+", parts);
    }
}