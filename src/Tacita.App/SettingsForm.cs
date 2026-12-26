using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Settings dialog: cards for hotkeys, behaviour and sound. Follows the Windows light/dark
/// app theme. Layout is table based (no pixel positions), so it scales with DPI and font.
/// </summary>
internal sealed class SettingsForm : Form
{
    private static string CapturePlaceholder => Loc.T("Click here, then press a key combination");

    private readonly Theme _theme = Theme.Detect();
    private readonly int _controlHeight;
    private readonly List<Control> _cards = new();
    private readonly ListBox _hotkeysList;
    private readonly FlatField _hotkeyInput;
    private readonly Label _hotkeyHint;
    private readonly FlatButton _addHotkeyButton;
    private readonly FlatButton _removeHotkeyButton;
    private readonly FlatCombo _modeBox;
    private readonly Label _modeHint;
    private readonly FlatCombo _startBox;
    private readonly CheckBox _enforceBox;
    private readonly CheckBox _soundBox;
    private readonly FlatCombo _soundStyleBox;
    private readonly FlatSlider _volumeBar;
    private readonly FlatButton _saveButton;
    private readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 1500 };
    private readonly FlatButton _previewMuteButton;
    private readonly FlatButton _previewUnmuteButton;
    private readonly FlatCombo _deviceBox;
    private readonly string _missingDeviceId = string.Empty;
    private readonly FlatButton _browseMuteSound;
    private readonly FlatButton _browseUnmuteSound;
    private readonly FlatField _muteSoundPath;
    private readonly FlatField _unmuteSoundPath;
    private readonly Control[] _customRows;
    private readonly CheckBox _overlayBox;
    private readonly CheckBox _keepOverlayBox;
    private readonly FlatCombo _overlayPositionBox;
    private readonly FlatCombo _overlayAnchorBox;
    private readonly FlatButton _placeOverlayButton;
    private double _overlayX;
    private double _overlayY;
    private readonly CheckBox _startupBox;
    private RemoteSettings _remote;
    private readonly Label _remoteStatus;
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
        int soundVolume,
        bool showOverlay,
        bool keepOverlay,
        string overlayPosition,
        double overlayX,
        double overlayY,
        string overlayAnchor,
        string startupState,
        IReadOnlyList<(string Id, string Name)> devices,
        bool startWithWindows,
        RemoteSettings remote)
    {
        _devices = devices;
        _remote = remote.Copy();

        Text = Loc.T("Tacita settings");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = true;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = _theme.Background;
        ForeColor = _theme.Text;
        Icon = TrayIcons.App;

        // Buttons take the exact height of a combo box in this font, so a row never looks uneven.
        _controlHeight = TextRenderer.MeasureText("Ag", Font).Height + 10;

        var root = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Dock = DockStyle.Top,
            Padding = new Padding(12, 12, 12, 0),
            BackColor = _theme.Background,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520));

        // --- Hotkeys card ---
        var hotkeysCard = NewCard(Loc.T("Hotkeys"));
        _hotkeysList = new ListBox
        {
            SelectionMode = SelectionMode.One,
            BorderStyle = BorderStyle.None,
            BackColor = _theme.Input,
            ForeColor = _theme.Text,
            IntegralHeight = false,
            AccessibleName = Loc.T("Hotkeys"),
        };
        var hotkeysFrame = new FlatFrame(_theme, _hotkeysList)
        {
            Dock = DockStyle.Fill,
            Height = 62,
            Margin = new Padding(0, 0, 8, 6),
        };
        foreach (var hk in hotkeys)
        {
            _hotkeysList.Items.Add(hk);
        }
        _hotkeysList.SelectedIndexChanged += (_, _) => UpdateHotkeyButtons();

        _removeHotkeyButton = NewButton(Loc.T("Remove"));
        _removeHotkeyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _removeHotkeyButton.Click += (_, _) => RemoveHotkey();

        _hotkeyInput = new FlatField(_theme, _controlHeight, CapturePlaceholder)
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            ForeColor = _theme.Subtle,
            Margin = new Padding(0, 3, 8, 3),
            AccessibleName = CapturePlaceholder,
        };
        _hotkeyInput.KeyDown += OnHotkeyKeyDown;
        _hotkeyInput.Enter += (_, _) =>
        {
            if (string.IsNullOrEmpty(_capturedHotkey))
            {
                _hotkeyInput.Text = Loc.T("Press a key combination...");
            }
        };
        _hotkeyInput.Leave += (_, _) =>
        {
            if (string.IsNullOrEmpty(_capturedHotkey))
            {
                _hotkeyInput.Text = CapturePlaceholder;
            }
        };

        _addHotkeyButton = NewButton(Loc.T("Add"));
        _addHotkeyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _addHotkeyButton.Click += (_, _) => AddHotkey();

        _hotkeyHint = NewHint(
            Loc.T("Single keys work for F1-F24, the numpad, Pause, ScrollLock and media keys. ") +
            Loc.T("Letters, digits and Space need Ctrl, Alt, Shift or Win."));

        hotkeysCard.Controls.Add(hotkeysFrame, 0, 1);
        hotkeysCard.SetColumnSpan(hotkeysFrame, 2);
        hotkeysCard.Controls.Add(_removeHotkeyButton, 2, 1);
        hotkeysCard.Controls.Add(_hotkeyInput, 0, 2);
        hotkeysCard.SetColumnSpan(_hotkeyInput, 2);
        hotkeysCard.Controls.Add(_addHotkeyButton, 2, 2);
        hotkeysCard.Controls.Add(_hotkeyHint, 0, 3);
        hotkeysCard.SetColumnSpan(_hotkeyHint, 3);

        // --- Behaviour card ---
        var behaviourCard = NewCard(Loc.T("Microphone and behaviour"));
        _deviceBox = NewCombo();
        _deviceBox.Items.Add(Loc.T("(System default)"));
        foreach (var (_, name) in _devices)
        {
            _deviceBox.Items.Add(name);
        }
        var deviceIndex = 0;
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            for (var i = 0; i < _devices.Count; i++)
            {
                if (_devices[i].Id == deviceId)
                {
                    deviceIndex = i + 1;
                    break;
                }
            }

            if (deviceIndex == 0)
            {
                // Unplugged right now. Without an entry, saving anything else would forget it.
                _missingDeviceId = deviceId;
                _deviceBox.Items.Add(Loc.T("(Chosen microphone, not connected)"));
                deviceIndex = _devices.Count + 1;
            }
        }
        _deviceBox.SelectedIndex = deviceIndex;

        _modeBox = NewCombo();
        _modeBox.Items.AddRange(new object[]
        {
            Loc.T("Toggle mute on each press"),
            Loc.T("Push to talk (hold the key)"),
        });
        _modeBox.SelectedIndex =
            string.Equals(mode, Settings.ModePushToTalk, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        _modeBox.SelectedIndexChanged += (_, _) => UpdateModeHint();
        _modeHint = NewHint(string.Empty);

        _startBox = NewCombo();
        _startBox.Items.AddRange(new object[]
        {
            Loc.T("Same as last time"),
            Loc.T("Unmuted"),
            Loc.T("Muted"),
        });
        _startBox.SelectedIndex = startupState switch
        {
            Settings.StartUnmuted => 1,
            Settings.StartMuted => 2,
            _ => 0,
        };

        _enforceBox = NewCheck(Loc.T("Re-apply mute when another app unmutes the microphone"), enforceMute);
        _overlayBox = NewCheck(Loc.T("Show a short on-screen notice when the state changes"), showOverlay);
        _keepOverlayBox = NewCheck(Loc.T("Keep the notice on screen while muted"), keepOverlay);
        _startupBox = NewCheck(Loc.T("Start with Windows"), startWithWindows);
        _overlayPositionBox = NewCombo();
        foreach (var entry in MuteOverlay.Positions)
        {
            _overlayPositionBox.Items.Add(Loc.T(entry.Label));
        }
        _overlayPositionBox.SelectedIndex = Math.Max(0, Array.FindIndex(
            MuteOverlay.Positions, p => p.Id == MuteOverlay.NormalizePosition(overlayPosition)));
        _overlayX = overlayX;
        _overlayY = overlayY;
        _overlayAnchorBox = NewCombo();
        foreach (var entry in MuteOverlay.Anchors)
        {
            _overlayAnchorBox.Items.Add(Loc.T(entry.Label));
        }
        _overlayAnchorBox.SelectedIndex = Math.Max(0, Array.FindIndex(
            MuteOverlay.Anchors, a => a.Id == MuteOverlay.NormalizeAnchor(overlayAnchor)));
        _placeOverlayButton = NewButton(Loc.T("Place..."));
        _placeOverlayButton.Click += (_, _) => PlaceOverlay();
        _overlayBox.CheckedChanged += (_, _) => UpdateOverlayControls();
        UpdateOverlayControls();

        AddRow(behaviourCard, 1, Loc.T("Microphone"), _deviceBox);
        AddRow(behaviourCard, 2, Loc.T("Mode"), _modeBox);
        behaviourCard.Controls.Add(_modeHint, 1, 3);
        behaviourCard.SetColumnSpan(_modeHint, 2);
        AddRow(behaviourCard, 4, Loc.T("On start"), _startBox);
        behaviourCard.Controls.Add(_enforceBox, 0, 5);
        behaviourCard.SetColumnSpan(_enforceBox, 3);
        behaviourCard.Controls.Add(_overlayBox, 0, 6);
        behaviourCard.SetColumnSpan(_overlayBox, 3);
        behaviourCard.Controls.Add(_keepOverlayBox, 0, 7);
        behaviourCard.SetColumnSpan(_keepOverlayBox, 3);
        AddRow(behaviourCard, 8, Loc.T("Notice position"), _overlayPositionBox);
        AddRow(behaviourCard, 9, Loc.T("Custom spot"), _overlayAnchorBox, _placeOverlayButton);
        behaviourCard.Controls.Add(_startupBox, 0, 10);
        behaviourCard.SetColumnSpan(_startupBox, 3);
        _remoteStatus = NewHint(string.Empty);
        _remoteStatus.TextAlign = ContentAlignment.MiddleLeft;
        _remoteStatus.ForeColor = _theme.Text;
        _remoteStatus.Margin = new Padding(0, 3, 0, 3);
        var remoteButton = NewButton(Loc.T("Configure..."));
        remoteButton.Click += (_, _) => EditRemote();
        AddRow(behaviourCard, 10, Loc.T("Remote control"), _remoteStatus, remoteButton);
        UpdateRemoteStatus();

        // --- Sound card ---
        var soundCard = NewCard(Loc.T("Sound"));
        _soundBox = NewCheck(Loc.T("Play a sound on mute and unmute"), playSound);
        _soundBox.CheckedChanged += (_, _) => UpdateSoundControls();

        _soundStyleBox = NewCombo();
        foreach (var entry in FeedbackTone.Styles)
        {
            _soundStyleBox.Items.Add(Loc.T(entry.Label));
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
        _soundStyleBox.SelectedIndexChanged += (_, _) => UpdateSoundControls();

        _volumeBar = new FlatSlider(_theme, _controlHeight, soundVolume)
        {
            Margin = new Padding(0, 3, 0, 3),
        };
        _preview.Volume = _volumeBar.Value;
        _volumeBar.ValueChanged += (_, _) => _preview.Volume = _volumeBar.Value;

        _previewMuteButton = NewButton(Loc.T("Play mute"));
        _previewMuteButton.Margin = new Padding(0, 0, 6, 0);
        _previewUnmuteButton = NewButton(Loc.T("Play unmute"));
        _previewUnmuteButton.Margin = new Padding(0);
        var previewFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(8, 0, 0, 0),
            BackColor = _theme.Card,
        };
        previewFlow.Controls.Add(_previewMuteButton);
        previewFlow.Controls.Add(_previewUnmuteButton);

        _muteSoundPath = NewPathBox(customMuteSound);
        _browseMuteSound = NewButton(Loc.T("Browse..."));
        _browseMuteSound.Click += (_, _) => BrowseSoundFile(_muteSoundPath, "mute");
        _unmuteSoundPath = NewPathBox(customUnmuteSound);
        _browseUnmuteSound = NewButton(Loc.T("Browse..."));
        _browseUnmuteSound.Click += (_, _) => BrowseSoundFile(_unmuteSoundPath, "unmute");
        _previewMuteButton.Click += (_, _) => _preview.PlayMuted(SoundStyle, _muteSoundPath.Text);
        _previewUnmuteButton.Click += (_, _) => _preview.PlayUnmuted(SoundStyle, _unmuteSoundPath.Text);

        soundCard.Controls.Add(_soundBox, 0, 1);
        soundCard.SetColumnSpan(_soundBox, 3);
        AddRow(soundCard, 2, Loc.T("Style"), _soundStyleBox, previewFlow);
        AddRow(soundCard, 3, Loc.T("Volume"), _volumeBar);
        var muteLabel = AddRow(soundCard, 4, Loc.T("Mute sound"), _muteSoundPath, _browseMuteSound);
        var unmuteLabel = AddRow(soundCard, 5, Loc.T("Unmute sound"), _unmuteSoundPath, _browseUnmuteSound);
        _customRows = new Control[] { muteLabel, _muteSoundPath, _browseMuteSound, unmuteLabel, _unmuteSoundPath, _browseUnmuteSound };

        // --- Buttons ---
        var ok = NewButton(Loc.T("Save"), primary: true);
        _saveButton = ok;
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            _saveButton.Text = Loc.T("Save");
        };
        ok.Click += (_, _) => ValidateAndSave();
        var cancel = NewButton(Loc.T("Close"));
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Margin = new Padding(8, 3, 0, 3);
        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0, 4, 0, 0),
            BackColor = _theme.Background,
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        root.Controls.Add(hotkeysCard);
        root.Controls.Add(behaviourCard);
        root.Controls.Add(soundCard);

        // Footer: the one-line about text on the left, Save / Close on the right.
        var footer = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            Dock = DockStyle.Bottom,
            Padding = new Padding(14, 6, 14, 10),
            BackColor = _theme.Background,
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(buttons, 1, 0);

        var appLink = NewLink(AppInfo.Name);
        appLink.Margin = new Padding(0);
        appLink.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo(AppInfo.RepoUrl) { UseShellExecute = true });
        var rest = new Label
        {
            Text = $" {AppInfo.Version} · © 2026 JamDevLab · {AppInfo.LicenseName}",
            AutoSize = true,
            ForeColor = _theme.Subtle,
            Margin = new Padding(0, 3, 0, 3),
        };
        var about = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            BackColor = _theme.Background,
        };
        about.Anchor = AnchorStyles.Left;
        about.Controls.Add(appLink);
        about.Controls.Add(rest);
        footer.Controls.Add(about, 0, 0);

        // The cards scroll when the screen is too short; the footer with Save and Close stays in view.
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = _theme.Background };
        scroll.Controls.Add(root);
        Controls.Add(scroll);
        Controls.Add(footer);

        // Fit the window to the real laid-out height (measuring before the handle exists overshoots).
        Load += (_, _) =>
        {
            var width = root.Padding.Horizontal + 520;
            ClientSize = new Size(width, 100);
            root.PerformLayout();
            var total = root.Height + footer.Height;
            var chrome = Height - ClientSize.Height;
            var available = Screen.FromControl(this).WorkingArea.Height - chrome;
            var needsScroll = total > available;
            ClientSize = new Size(
                width + (needsScroll ? SystemInformation.VerticalScrollBarWidth : 0),
                Math.Min(total, available));
            CenterToScreen();
        };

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
            return _deviceBox.SelectedIndex <= _devices.Count
                ? _devices[_deviceBox.SelectedIndex - 1].Id
                : _missingDeviceId;
        }
    }

    public string Mode => _modeBox.SelectedIndex == 1 ? Settings.ModePushToTalk : Settings.ModeToggle;

    public bool EnforceMute => _enforceBox.Checked;

    public bool PlaySound => _soundBox.Checked;

    public string SoundStyle =>
        _soundStyleBox.SelectedIndex >= 0 &&
        _soundStyleBox.SelectedIndex < FeedbackTone.Styles.Length
            ? FeedbackTone.Styles[_soundStyleBox.SelectedIndex].Id
            : FeedbackTone.DefaultStyle;

    public int SoundVolume => _volumeBar.Value;

    public string CustomMuteSound => _muteSoundPath.Text;

    public string CustomUnmuteSound => _unmuteSoundPath.Text;

    public string StartupState => _startBox.SelectedIndex switch
    {
        1 => Settings.StartUnmuted,
        2 => Settings.StartMuted,
        _ => Settings.StartLast,
    };

    /// <summary>Raised when the user clicks Save and the input is valid; the dialog stays open.</summary>
    public event EventHandler? Saved;

    public bool ShowOverlay => _overlayBox.Checked;

    public bool KeepOverlay => _keepOverlayBox.Checked;

    public double OverlayX => _overlayX;

    public double OverlayY => _overlayY;

    public string OverlayAnchor => MuteOverlay.Anchors[Math.Max(0, _overlayAnchorBox.SelectedIndex)].Id;

    public string OverlayPosition => MuteOverlay.Positions[Math.Max(0, _overlayPositionBox.SelectedIndex)].Id;

    public bool StartWithWindows => _startupBox.Checked;

    public RemoteSettings Remote => _remote.Copy();

    private void EditRemote()
    {
        using var dialog = new RemoteForm(_remote);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _remote = dialog.Result;
            UpdateRemoteStatus();
        }
    }

    private void UpdateRemoteStatus() => _remoteStatus.Text = !_remote.Enabled
        ? Loc.T("Off")
        : _remote.AllowLan ? Loc.F("On, network, port {0}", _remote.Port) : Loc.F("On, this PC only, port {0}", _remote.Port);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _preview.Dispose();
            _saveTimer.Dispose();
        }
        base.Dispose(disposing);
    }

    private void UpdateModeHint()
    {
        _modeHint.Text = Mode == Settings.ModePushToTalk
            ? Loc.T("The microphone is muted while idle and opens only while the hotkey is held. It always starts muted; \"On start\" is ignored.")
            : Loc.T("Each press flips the microphone between muted and open.");
    }

    private void UpdateSoundControls()
    {
        var enabled = _soundBox.Checked;
        _soundStyleBox.Enabled = enabled;
        _volumeBar.Enabled = enabled;
        _previewMuteButton.Enabled = enabled;
        _previewUnmuteButton.Enabled = enabled;

        // The file pickers only matter for the custom style; hiding them keeps the dialog short.
        var custom = SoundStyle == FeedbackTone.StyleCustom;
        foreach (var control in _customRows)
        {
            control.Visible = custom;
            control.Enabled = enabled;
        }
    }

    private void UpdateOverlayControls()
    {
        _keepOverlayBox.Enabled = _overlayBox.Checked;
        _overlayPositionBox.Enabled = _overlayBox.Checked;
        _overlayAnchorBox.Enabled = _overlayBox.Checked;
        _placeOverlayButton.Enabled = _overlayBox.Checked;
    }

    private void PlaceOverlay()
    {
        using var placer = new OverlayPlacer(_overlayX, _overlayY, OverlayAnchor);
        if (placer.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _overlayX = placer.X;
        _overlayY = placer.Y;
        _overlayPositionBox.SelectedIndex = Array.FindIndex(MuteOverlay.Positions, p => p.Id == "custom");
    }

    private LinkLabel NewLink(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        LinkColor = _theme.Accent,
        ActiveLinkColor = _theme.AccentHover,
        VisitedLinkColor = _theme.Accent,
        LinkBehavior = LinkBehavior.HoverUnderline,
        BackColor = _theme.Background,
    };

    private void UpdateHotkeyButtons()
    {
        _removeHotkeyButton.Enabled = _hotkeysList.SelectedIndex >= 0;
    }

    private void AddHotkey()
    {
        string text = _capturedHotkey;
        if (string.IsNullOrWhiteSpace(text))
        {
            _hotkeyHint.Text = Loc.T("Please press a key combination first.");
            _hotkeyHint.ForeColor = _theme.Error;
            return;
        }

        if (_hotkeysList.Items.Contains(text))
        {
            // Windows refuses the same combination twice, and then none of the hotkeys would be saved.
            _hotkeyHint.Text = Loc.T("This hotkey is already in the list.");
            _hotkeyHint.ForeColor = _theme.Error;
            return;
        }

        if (HotkeyBinding.TryParse(text, out var binding, out var error) && binding.IsValid)
        {
            _hotkeysList.Items.Add(text);
            _capturedHotkey = "";
            _hotkeyInput.Text = CapturePlaceholder;
            _hotkeyInput.ForeColor = _theme.Subtle;
            _hotkeyHint.Text = Loc.T("Added. Press another key for more hotkeys, or Save to finish.");
            _hotkeyHint.ForeColor = _theme.Subtle;
            UpdateHotkeyButtons();
        }
        else
        {
            _hotkeyHint.Text = error;
            _hotkeyHint.ForeColor = _theme.Error;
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

    private void ValidateAndSave()
    {
        if (_hotkeysList.Items.Count == 0)
        {
            _hotkeyHint.Text = Loc.T("At least one hotkey is required. Press a key combination and click Add.");
            _hotkeyHint.ForeColor = _theme.Error;
            return;
        }

        _hotkeyHint.ForeColor = _theme.Subtle;
        Saved?.Invoke(this, EventArgs.Empty);

        // Brief confirmation on the button, since the dialog stays open.
        _saveButton.Text = Loc.T("Saved");
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void BrowseSoundFile(FlatField textBox, string type)
    {
        using var dialog = new OpenFileDialog
        {
            Title = Loc.T($"Select {type} sound"),
            Filter = Loc.T("WAV files (*.wav)|*.wav|All files (*.*)|*.*"),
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
            _hotkeyHint.Text = Loc.F("{0} ... press a real key.", DescribeModifiers(e));
            _hotkeyHint.ForeColor = _theme.Subtle;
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
        if (!HotkeyBinding.TryParse(candidate.ToString(), out _, out _))
        {
            // Without a name the key could be captured here but never added.
            _hotkeyHint.Text = HotkeyBinding.Validate(candidate, out _)
                ? Loc.T("This key cannot be used as a hotkey. Please choose another one.")
                : Loc.T("This key alone would no longer work in other programs. Add Ctrl, Alt, Shift or Win, or use F1-F24, a numpad key or a media key.");
            _hotkeyHint.ForeColor = _theme.Error;
            return;
        }

        _hotkeyInput.Text = candidate.ToString();
        _hotkeyInput.ForeColor = _theme.Text;
        _capturedHotkey = candidate.ToString();
        _hotkeyHint.Text = Loc.T("Click 'Add' to add this hotkey, or press another key.");
        _hotkeyHint.ForeColor = _theme.Subtle;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyNativeTheme();
    }

    /// <summary>Dark title bar and dark scrollbars/combos. Cosmetic: failures are ignored.</summary>
    private void ApplyNativeTheme()
    {
        if (!_theme.IsDark)
        {
            return;
        }

        try
        {
            var on = 1;
            // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Windows 10 20H1 and later).
            Win32.DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int));
            Win32.SetWindowTheme(_hotkeysList.Handle, "DarkMode_Explorer", null);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: keep the light chrome.
        }
    }

    private TableLayoutPanel NewCard(string title)
    {
        var card = new RoundedCard(_theme)
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            ColumnCount = 3,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 8),
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var header = new Label
        {
            Text = title.ToUpperInvariant(),
            AutoSize = true,
            Font = new Font(Font.FontFamily, 8.5f, FontStyle.Bold),
            ForeColor = _theme.Accent,
            Margin = new Padding(0, 0, 0, 4),
        };
        card.Controls.Add(header, 0, 0);
        card.SetColumnSpan(header, 3);
        _cards.Add(card);
        return card;
    }

    private Label AddRow(TableLayoutPanel card, int row, string label, Control main, Control? trailing = null)
    {
        var caption = new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = _theme.Text,
            Margin = new Padding(0, 4, 0, 4),
        };
        main.Dock = DockStyle.Fill;
        if (main is not Label)
        {
            main.AccessibleName = label;
        }

        if (trailing is FlatButton)
        {
            trailing.AccessibleName = $"{label}: {trailing.Text}"; // "Browse..." exists twice
        }

        card.Controls.Add(caption, 0, row);
        if (trailing is null)
        {
            card.Controls.Add(main, 1, row);
            card.SetColumnSpan(main, 2);
        }
        else
        {
            card.Controls.Add(main, 1, row);
            trailing.Anchor = AnchorStyles.Right;
            card.Controls.Add(trailing, 2, row);
        }

        return caption;
    }

    private Label NewHint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        MaximumSize = new Size(480, 0),
        ForeColor = _theme.Subtle,
        Margin = new Padding(0, 2, 0, 2),
    };

    private CheckBox NewCheck(string text, bool isChecked) => new()
    {
        Text = text,
        AutoSize = true,
        Checked = isChecked,
        ForeColor = _theme.Text,
        Margin = new Padding(0, 4, 0, 2),
    };

    private FlatCombo NewCombo() => new(_theme, _controlHeight)
    {
        Margin = new Padding(0, 3, 0, 3),
    };

    private FlatField NewPathBox(string text) => new(_theme, _controlHeight, text)
    {
        ReadOnly = true,
        Margin = new Padding(0, 3, 8, 3),
    };

    private FlatButton NewButton(string text, bool primary = false) =>
        new(text, _theme, primary) { FixedHeight = _controlHeight, Margin = new Padding(0, 3, 0, 3) };

    private static bool IsModifierKey(Keys key) =>
        key is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
            or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
            or Keys.Menu or Keys.LMenu or Keys.RMenu
            or Keys.LWin or Keys.RWin;

    private static string DescribeModifiers(KeyEventArgs e)
    {
        var parts = new List<string>(4);
        if (e.Control) parts.Add(Loc.T("Ctrl"));
        if (e.Alt) parts.Add("Alt");
        if (e.Shift) parts.Add(Loc.T("Shift"));
        if (Win32.IsKeyDown(0x5B) || Win32.IsKeyDown(0x5C)) parts.Add("Win");
        return parts.Count == 0 ? Loc.T("No modifier") : string.Join("+", parts);
    }
}
