using System.Drawing;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>Small settings dialog with live key capture. No .resx, no designer files.</summary>
internal sealed class SettingsForm : Form
{
    private readonly TextBox _hotkeyBox;
    private readonly Label _hotkeyHint;
    private readonly ComboBox _modeBox;
    private readonly Label _modeHint;
    private readonly CheckBox _enforceBox;
    private readonly CheckBox _soundBox;
    private readonly ComboBox _soundStyleBox;
    private readonly Button _previewButton;
    private readonly CheckBox _startupBox;
    private readonly FeedbackTone _preview = new();
    private HotkeyBinding _binding;

    public SettingsForm(
        string hotkey,
        string mode,
        bool enforceMute,
        bool playSound,
        string soundStyle,
        bool startWithWindows)
    {
        if (!HotkeyBinding.TryParse(hotkey, out _binding, out _) || !_binding.IsValid)
        {
            _binding = HotkeyBinding.Default;
        }

        Text = "Tacita settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(470, 364);
        AutoScaleMode = AutoScaleMode.Font;
        Icon = TrayIcons.App;

        var hotkeyLabel = new Label
        {
            Text = "Hotkey",
            Location = new Point(16, 24),
            AutoSize = true,
        };

        _hotkeyBox = new TextBox
        {
            Location = new Point(120, 20),
            Width = 330,
            ReadOnly = true,
            Text = _binding.ToString(),
        };
        _hotkeyBox.KeyDown += OnHotkeyKeyDown;
        _hotkeyBox.Enter += (_, _) => _hotkeyBox.Text = "Press a key combination...";
        _hotkeyBox.Leave += (_, _) => _hotkeyBox.Text = _binding.ToString();

        _hotkeyHint = new Label
        {
            Location = new Point(120, 48),
            Size = new Size(330, 36),
            Text = "Click the box and press the new combination. " +
                   "Single keys work for F1-F24, the numpad and media keys.",
            ForeColor = SystemColors.GrayText,
        };

        var modeLabel = new Label
        {
            Text = "Mode",
            Location = new Point(16, 106),
            AutoSize = true,
        };

        _modeBox = new ComboBox
        {
            Location = new Point(120, 102),
            Width = 330,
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
            Location = new Point(120, 130),
            Size = new Size(330, 32),
            ForeColor = SystemColors.GrayText,
        };

        _enforceBox = new CheckBox
        {
            Text = "Re-apply mute when another app unmutes the microphone",
            Location = new Point(16, 172),
            AutoSize = true,
            Checked = enforceMute,
        };

        _soundBox = new CheckBox
        {
            Text = "Play a sound on mute and unmute",
            Location = new Point(16, 200),
            AutoSize = true,
            Checked = playSound,
        };
        _soundBox.CheckedChanged += (_, _) => UpdateSoundControls();

        var soundLabel = new Label
        {
            Text = "Sound",
            Location = new Point(36, 232),
            AutoSize = true,
        };

        _soundStyleBox = new ComboBox
        {
            Location = new Point(120, 228),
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
            Location = new Point(350, 226),
            Size = new Size(100, 26),
        };
        _previewButton.Click += (_, _) => _preview.PlayUnmuted(SoundStyle);

        _startupBox = new CheckBox
        {
            Text = "Start with Windows",
            Location = new Point(16, 268),
            AutoSize = true,
            Checked = startWithWindows,
        };

        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(280, 318),
            Size = new Size(80, 28),
        };

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(370, 318),
            Size = new Size(80, 28),
        };

        Controls.AddRange(new Control[]
        {
            hotkeyLabel,
            _hotkeyBox,
            _hotkeyHint,
            modeLabel,
            _modeBox,
            _modeHint,
            _enforceBox,
            _soundBox,
            soundLabel,
            _soundStyleBox,
            _previewButton,
            _startupBox,
            ok,
            cancel,
        });

        AcceptButton = ok;
        CancelButton = cancel;

        UpdateModeHint();
        UpdateSoundControls();
    }

    public HotkeyBinding Binding => _binding;

    public string Mode => _modeBox.SelectedIndex == 1 ? Settings.ModePushToTalk : Settings.ModeToggle;

    public bool EnforceMute => _enforceBox.Checked;

    public bool PlaySound => _soundBox.Checked;

    public string SoundStyle =>
        _soundStyleBox.SelectedIndex >= 0 &&
        _soundStyleBox.SelectedIndex < FeedbackTone.Styles.Length
            ? FeedbackTone.Styles[_soundStyleBox.SelectedIndex].Id
            : FeedbackTone.StyleTone;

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
    }

    private void OnHotkeyKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.Tab && e.Modifiers == Keys.None)
        {
            e.Handled = false;
            e.SuppressKeyPress = false;
            SelectNextControl(_hotkeyBox, forward: true, tabStopOnly: true, nested: true, wrap: true);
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

        _binding = candidate;
        _hotkeyBox.Text = candidate.ToString();
        _hotkeyHint.Text = "Press OK to save. The new hotkey takes effect immediately.";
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
        if (e.Control)
        {
            parts.Add("Ctrl");
        }

        if (e.Alt)
        {
            parts.Add("Alt");
        }

        if (e.Shift)
        {
            parts.Add("Shift");
        }

        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C))
        {
            parts.Add("Win");
        }

        return parts.Count == 0 ? "No modifier" : string.Join("+", parts);
    }
}
