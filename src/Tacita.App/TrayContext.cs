using System.Diagnostics;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>Tray icon, menu, hotkey and the coordinator that owns the microphone state.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private const int MaxTooltipLength = 63;

    private readonly FileLog _log;
    private readonly SettingsStore _store;
    private readonly Settings _settings;
    private readonly UiDispatcher _ui;
    private readonly SoundEndpointTargetFactory _factory;
    private readonly MuteCoordinator _coordinator;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _pushToTalkItem;
    private readonly ToolStripMenuItem _enforceItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly HotkeyWindow _hotkey;
    private readonly FeedbackTone _tones;
    private MicState _lastAudibleState = MicState.Unknown;
    private bool _suppressSound;
    private bool _settingsOpen;
    private MuteOverlay? _overlay;
    private bool _exiting;

    public TrayContext(FileLog log)
    {
        _log = log;
        _store = new SettingsStore(log);
        _settings = _store.Load();
        _ui = new UiDispatcher();
        _tones = new FeedbackTone { Volume = _settings.SoundVolume };

        _factory = new SoundEndpointTargetFactory(log);
        if (!string.IsNullOrWhiteSpace(_settings.DeviceId))
        {
            _factory.SetPreferredDevice(_settings.DeviceId);
        }

        _coordinator = new MuteCoordinator(
            _factory,
            log,
            new MuteCoordinatorOptions
            {
                EnforceMute = _settings.EnforceMute,
                Start = _settings.StartupState switch
                {
                    Settings.StartMuted => StartState.Muted,
                    Settings.StartUnmuted => StartState.Unmuted,
                    // "last": without a remembered state, keep what the device reports.
                    _ => _settings.LastMuted switch
                    {
                        true => StartState.Muted,
                        false => StartState.Unmuted,
                        null => StartState.Adopt,
                    },
                },
            });

        _coordinator.Changed += (_, snapshot) => _ui.Post(() => ApplySnapshot(snapshot));
        _factory.VolumeChanged += (_, _) => _ui.Post(_coordinator.OnExternalChange);
        _factory.DeviceChanged += (_, _) => _ui.Post(_coordinator.OnDeviceChanged);

        _statusItem = new ToolStripMenuItem { Enabled = false };

        _toggleItem = new ToolStripMenuItem(IsPushToTalk ? "Toggle mute (manual)" : "Toggle mute");
        _toggleItem.Click += (_, _) => _coordinator.Toggle();

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => OpenSettings();

        _enforceItem = new ToolStripMenuItem("Enforce mute")
        {
            CheckOnClick = true,
            Checked = _settings.EnforceMute,
        };
        _enforceItem.Click += (_, _) => SetEnforcement(_enforceItem.Checked);

        _pushToTalkItem = new ToolStripMenuItem("Push to talk")
        {
            CheckOnClick = true,
            Checked = IsPushToTalk,
        };
        _pushToTalkItem.Click += (_, _) => SetPushToTalk(_pushToTalkItem.Checked);

        _startupItem = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
        _startupItem.Checked = Autostart.IsEnabled();
        _startupItem.Click += (_, _) => SetAutostart(_startupItem.Checked);

        var logItem = new ToolStripMenuItem("Open log");
        logItem.Click += (_, _) => OpenLog();

        var aboutItem = new ToolStripMenuItem("About Tacita...");
        aboutItem.Click += (_, _) => ShowAbout();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitThread();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            _toggleItem,
            settingsItem,
            new ToolStripSeparator(),
            _enforceItem,
            _pushToTalkItem,
            _startupItem,
            logItem,
            aboutItem,
            new ToolStripSeparator(),
            exitItem,
        });
        MenuTheme.Apply(_menu, Theme.Detect());
        // The user can switch Windows between light and dark while Tacita runs.
        _menu.Opening += (_, _) => MenuTheme.Apply(_menu, Theme.Detect());

        _tray = new NotifyIcon
        {
            Icon = TrayIcons.Unknown,
            Text = "Tacita",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        _tray.MouseClick += OnTrayClick;
        _tray.MouseDoubleClick += OnTrayDoubleClick;

        _hotkey = new HotkeyWindow { TrackRelease = IsPushToTalk };
        _hotkey.Pressed += (_, _) => OnHotkeyPressed();
        _hotkey.Released += (_, _) => _coordinator.EndPushToTalk();
        RegisterHotkeysAtStartup();

        // The state the app starts in is not a user action, so it gets no tone. The
        // dispatcher invokes synchronously on this thread, hence a flag instead of
        // fixing the remembered state afterwards.
        _suppressSound = true;
        _coordinator.Start();

        if (IsPushToTalk)
        {
            // Push-to-talk starts muted; holding the key is what opens the microphone.
            _coordinator.SetMuted(true);
        }

        ApplySnapshot(_coordinator.Snapshot);
        _suppressSound = false;

        SingleInstanceIpc.StartServer(() => _ui.Post(_coordinator.Toggle));

        _log.Info($"Tacita started. Settings: {_store.FilePath}");
    }

    protected override void ExitThreadCore()
    {
        if (!_exiting)
        {
            _exiting = true;
            _tray.Visible = false;

            try
            {
                _hotkey.Dispose();
            }
            catch (Exception ex)
            {
                _log.Warn($"Could not release the hotkey: {ex.Message}");
            }

            // Opens the microphone, so nobody is left silently muted.
            try
            {
                _coordinator.Dispose();
            }
            catch (Exception ex)
            {
                _log.Error("Could not restore the microphone on exit.", ex);
            }

            try
            {
                _factory.Dispose();
            }
            catch (Exception ex)
            {
                _log.Warn($"Could not release the audio backend: {ex.Message}");
            }

            _overlay?.Dispose();
            _tray.Dispose();
            _menu.Dispose();
            _ui.Dispose();

            try
            {
                _tones.Dispose();
            }
            catch
            {
                // Sound is optional; never block shutdown on it.
            }

            _log.Info("Tacita stopped.");
        }

        base.ExitThreadCore();
    }

    private bool IsPushToTalk =>
        string.Equals(_settings.Mode, Settings.ModePushToTalk, StringComparison.OrdinalIgnoreCase);

    private void OnHotkeyPressed()
    {
        if (IsPushToTalk)
        {
            _coordinator.BeginPushToTalk();
        }
        else
        {
            _coordinator.Toggle();
        }
    }

    private void OnTrayClick(object? sender, MouseEventArgs e)
    {
        // NotifyIcon reports Clicks = 0 in MouseUp but 1 in MouseClick, so MouseClick is the
        // event to use. A double click raises MouseClick for its first click too.
        if (e.Button == MouseButtons.Left)
        {
            _coordinator.Toggle();
        }
    }

    private void OnTrayDoubleClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        // The first click of the double click already toggled the microphone. Undo that
        // quietly (no tone, no overlay), then open the settings.
        _suppressSound = true;
        try
        {
            _coordinator.Toggle();
        }
        finally
        {
            _suppressSound = false;
        }

        OpenSettings();
    }

    private void ShowAbout()
    {
        using var about = new AboutForm();
        about.ShowDialog();
    }

    private void RegisterHotkeysAtStartup()
    {
        var bindings = new List<HotkeyBinding>();
        foreach (var hotkeyStr in _settings.Hotkeys)
        {
            if (HotkeyBinding.TryParse(hotkeyStr, out var binding, out _))
            {
                bindings.Add(binding);
            }
        }

        if (bindings.Count == 0)
        {
            bindings.Add(HotkeyBinding.Default);
            _settings.Hotkeys = new List<string> { HotkeyBinding.Default.ToString() };
            _store.Save(_settings);
        }

        if (TryApplyHotkeys(bindings, out var failure))
        {
            var primary = bindings[0];
            _log.Info($"Hotkeys registered: {string.Join(", ", bindings)}.");
            UpdateHotkeyDisplay(primary);
            return;
        }

        _toggleItem.ShortcutKeyDisplayString = "(unavailable)";
        _log.Warn(failure);
        Notify("Tacita", $"{failure} Open Settings to choose another one.", ToolTipIcon.Warning);
    }

    /// <summary>Registers multiple hotkeys and keeps the previous ones on failure.</summary>
    private bool TryApplyHotkeys(IReadOnlyList<HotkeyBinding> bindings, out string error)
    {
        var previous = _hotkey.RegisteredBindings.ToList();

        if (_hotkey.TryRegister(bindings, out error))
        {
            var primary = bindings[0];
            UpdateHotkeyDisplay(primary);
            return true;
        }

        // Rollback
        _hotkey.TryRegister(previous, out _);
        if (previous.Count > 0)
        {
            UpdateHotkeyDisplay(previous[0]);
        }

        return false;
    }

    private void UpdateHotkeyDisplay(HotkeyBinding binding)
    {
        var display = IsPushToTalk ? $"{binding} (hold)" : binding.ToString();
        if (_hotkey.RegisteredBindings.Count > 1)
        {
            display += $" +{_hotkey.RegisteredBindings.Count - 1} more";
        }
        _toggleItem.ShortcutKeyDisplayString = display;
    }

    private void OpenSettings()
    {
        if (_settingsOpen)
        {
            return;
        }

        _settingsOpen = true;
        try
        {
            ShowSettingsDialog();
        }
        finally
        {
            _settingsOpen = false;
        }
    }

    private void ShowSettingsDialog()
    {
        using var form = new SettingsForm(
            _settings.Hotkeys,
            _settings.DeviceId,
            _settings.Mode,
            _settings.EnforceMute,
            _settings.PlaySound,
            _settings.SoundStyle,
            _settings.CustomMuteSound,
            _settings.CustomUnmuteSound,
            _settings.SoundVolume,
            _settings.ShowOverlay,
            _settings.OverlayPosition,
            _settings.OverlayX,
            _settings.OverlayY,
            _settings.StartupState,
            _factory.GetCaptureDevices(),
            Autostart.IsEnabled());

        if (form.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        var modeChanged = !string.Equals(_settings.Mode, form.Mode, StringComparison.OrdinalIgnoreCase);
        _settings.Mode = form.Mode;
        _settings.EnforceMute = form.EnforceMute;
        _coordinator.EnforceMute = form.EnforceMute;
        _enforceItem.Checked = form.EnforceMute;
        _settings.PlaySound = form.PlaySound;
        _settings.SoundStyle = form.SoundStyle;
        _settings.SoundVolume = form.SoundVolume;
        _tones.Volume = form.SoundVolume;
        _settings.ShowOverlay = form.ShowOverlay;
        _settings.OverlayPosition = form.OverlayPosition;
        _settings.OverlayX = form.OverlayX;
        _settings.OverlayY = form.OverlayY;
        _settings.StartupState = form.StartupState;
        _settings.CustomMuteSound = form.CustomMuteSound;
        _settings.CustomUnmuteSound = form.CustomUnmuteSound;

        var deviceChanged = !string.Equals(_settings.DeviceId, form.DeviceId, StringComparison.OrdinalIgnoreCase);
        if (deviceChanged)
        {
            _settings.DeviceId = form.DeviceId;
            _factory.SetPreferredDevice(_settings.DeviceId);
            _log.Info($"Microphone changed to: {form.DeviceId}");
        }

        _hotkey.TrackRelease = IsPushToTalk;

        if (modeChanged)
        {
            _coordinator.EndPushToTalk();

            if (IsPushToTalk)
            {
                // Switching to push-to-talk idles muted; otherwise the first key press
                // would only ever mute the microphone.
                _coordinator.SetMuted(true);
                _log.Info("Push-to-talk enabled; the microphone is muted while idle.");
                _toggleItem.Text = "Toggle mute (manual)";
            }
            else
            {
                _log.Info("Push-to-talk disabled; the hotkey toggles the microphone again.");
                _toggleItem.Text = "Toggle mute";
            }
        }

        var newHotkeyStrings = form.Hotkeys.ToList();
        if (!newHotkeyStrings.SequenceEqual(_settings.Hotkeys))
        {
            var newBindings = new List<HotkeyBinding>();
            foreach (var hk in newHotkeyStrings)
            {
                if (HotkeyBinding.TryParse(hk, out var binding, out _) && binding.IsValid)
                {
                    newBindings.Add(binding);
                }
            }

            if (newBindings.Count == 0)
            {
                newBindings.Add(HotkeyBinding.Default);
                newHotkeyStrings = new List<string> { HotkeyBinding.Default.ToString() };
            }

            if (TryApplyHotkeys(newBindings, out var error))
            {
                _settings.Hotkeys = newHotkeyStrings;
                _log.Info($"Hotkeys changed to: {string.Join(", ", newHotkeyStrings)}.");
            }
            else
            {
                _log.Warn(error);
                Notify("Hotkey not registered", $"{error} The previous hotkeys stay active.", ToolTipIcon.Warning);
            }
        }
        else if (_hotkey.RegisteredBindings.Count > 0)
        {
            UpdateHotkeyDisplay(_hotkey.RegisteredBindings[0]);
        }

        try
        {
            if (Autostart.IsEnabled() != form.StartWithWindows)
            {
                Autostart.Set(form.StartWithWindows);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Could not change the autostart entry.", ex);
            Notify("Tacita", "Could not change the autostart entry. See the log.", ToolTipIcon.Error);
        }

        _startupItem.Checked = Autostart.IsEnabled();
        _store.Save(_settings);
    }

    private void ApplySnapshot(MuteSnapshot snapshot)
    {
        _tray.Icon = snapshot.Effective switch
        {
            MicState.Muted => TrayIcons.Muted,
            MicState.Unknown => TrayIcons.Unknown,
            _ => TrayIcons.Active,
        };

        var state = snapshot.Effective switch
        {
            MicState.Muted => "muted",
            MicState.Unknown => "state unknown",
            _ => "open",
        };

        var device = string.IsNullOrWhiteSpace(snapshot.DeviceName) ? string.Empty : $" - {snapshot.DeviceName}";
        var status = $"Microphone {state}{device}";
        _statusItem.Text = snapshot.HasError ? $"{status} (error, see log)" : status;
        _tray.Text = Truncate($"Tacita: {status}", MaxTooltipLength);

        if (snapshot.Effective == MicState.Unknown)
        {
            return;
        }

        var previous = _lastAudibleState;
        _lastAudibleState = snapshot.Effective;
        RememberState(snapshot.Effective == MicState.Muted);

        if (_suppressSound || snapshot.Effective == previous)
        {
            return;
        }

        var unmuted = snapshot.Effective != MicState.Muted;
        if (unmuted && previous != MicState.Muted)
        {
            return;
        }

        if (_settings.PlaySound)
        {
            if (unmuted)
            {
                _tones.PlayUnmuted(_settings.SoundStyle, _settings.CustomUnmuteSound);
            }
            else
            {
                _tones.PlayMuted(_settings.SoundStyle, _settings.CustomMuteSound);
            }
        }

        if (_settings.ShowOverlay)
        {
            _overlay ??= new MuteOverlay();
            _overlay.ShowState(snapshot.Effective, _settings.OverlayPosition, _settings.OverlayX, _settings.OverlayY);
        }
    }

    /// <summary>
    /// Stores the real state for the "last state" startup option. Skipped in push to talk, where
    /// the state flips on every key press and the app always starts muted anyway.
    /// </summary>
    private void RememberState(bool muted)
    {
        if (IsPushToTalk || _settings.LastMuted == muted)
        {
            return;
        }

        _settings.LastMuted = muted;
        _store.Save(_settings);
    }

    private void SetEnforcement(bool enabled)
    {
        _settings.EnforceMute = enabled;
        _coordinator.EnforceMute = enabled;
        _store.Save(_settings);
    }

    private void SetPushToTalk(bool enabled)
    {
        var mode = enabled ? Settings.ModePushToTalk : Settings.ModeToggle;
        if (string.Equals(_settings.Mode, mode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Mode = mode;
        _hotkey.TrackRelease = enabled;

        if (enabled)
        {
            _coordinator.EndPushToTalk();
            _coordinator.SetMuted(true);
            _log.Info("Push-to-talk enabled; the microphone is muted while idle.");
            _toggleItem.Text = "Toggle mute (manual)";
        }
        else
        {
            _log.Info("Push-to-talk disabled; the hotkey toggles the microphone again.");
            _toggleItem.Text = "Toggle mute";
        }

        _store.Save(_settings);
    }

    private void SetAutostart(bool enabled)
    {
        try
        {
            Autostart.Set(enabled);
        }
        catch (Exception ex)
        {
            _log.Error("Could not change the autostart entry.", ex);
            _startupItem.Checked = Autostart.IsEnabled();
            Notify("Tacita", "Could not change the autostart entry. See the log.", ToolTipIcon.Error);
        }
    }

    private void OpenLog()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_log.FilePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _log.Error("Could not open the log file.", ex);
        }
    }

    private void Notify(string title, string text, ToolTipIcon icon)
    {
        _tray.ShowBalloonTip(4000, title, text, icon);
    }

    private static string Truncate(string text, int length) =>
        text.Length <= length ? text : text[..length];
}
