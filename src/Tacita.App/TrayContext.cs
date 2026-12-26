using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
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
    private readonly ToolStripMenuItem _overlayItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly HotkeyWindow _hotkey;
    private readonly FeedbackTone _tones;
    private MicState _lastAudibleState = MicState.Unknown;
    private bool _suppressSound;
    private volatile MicState _micState = MicState.Unknown;
    private RemoteServer? _remote;
    private bool _restartRequested;
    private bool _settingsOpen;
    private MuteOverlay? _overlay;
    private bool _exiting;
    private readonly System.Windows.Forms.Timer _recheck = new() { Interval = 300 };

    public TrayContext(FileLog log)
    {
        _log = log;
        _store = new SettingsStore(log);
        _settings = _store.Load();
        Loc.Use(_settings.Language);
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
                // Push-to-talk starts muted; holding the key is what opens the microphone.
                Start = IsPushToTalk ? StartState.Muted : _settings.StartupState switch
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
        // Enforcement is rate limited. Look once more afterwards, otherwise an unmute inside the
        // pause would stay unnoticed until the next change.
        _recheck.Tick += (_, _) =>
        {
            _recheck.Stop();
            _coordinator.OnExternalChange();
        };
        _factory.VolumeChanged += (_, _) => _ui.Post(() =>
        {
            _coordinator.OnExternalChange();
            _recheck.Stop();
            _recheck.Start();
        });
        // Windows ends the process at logoff without the normal exit path.
        SystemEvents.SessionEnded += OnSessionEnded;
        _factory.DeviceChanged += (_, _) => _ui.Post(_coordinator.OnDeviceChanged);

        _statusItem = new ToolStripMenuItem { Enabled = false };

        _toggleItem = new ToolStripMenuItem(IsPushToTalk ? Loc.T("Toggle mute (manual)") : Loc.T("Toggle mute"));
        _toggleItem.Click += (_, _) => _coordinator.Toggle();

        var settingsItem = new ToolStripMenuItem(Loc.T("Settings..."));
        settingsItem.Click += (_, _) => OpenSettings();

        _enforceItem = new ToolStripMenuItem(Loc.T("Enforce mute"))
        {
            CheckOnClick = true,
            Checked = _settings.EnforceMute,
        };
        _enforceItem.Click += (_, _) => SetEnforcement(_enforceItem.Checked);

        _overlayItem = new ToolStripMenuItem(Loc.T("On-screen notice"))
        {
            CheckOnClick = true,
            Checked = _settings.ShowOverlay,
        };
        _overlayItem.Click += (_, _) =>
        {
            _settings.ShowOverlay = _overlayItem.Checked;
            _store.Save(_settings);
            UpdateOverlay(_coordinator.Snapshot.Effective, changed: false);
        };

        _pushToTalkItem = new ToolStripMenuItem(Loc.T("Push to talk"))
        {
            CheckOnClick = true,
            Checked = IsPushToTalk,
        };
        _pushToTalkItem.Click += (_, _) => SetPushToTalk(_pushToTalkItem.Checked);

        _startupItem = new ToolStripMenuItem(Loc.T("Start with Windows")) { CheckOnClick = true };
        _startupItem.Checked = Autostart.IsEnabled();
        _startupItem.Click += (_, _) => SetAutostart(_startupItem.Checked);

        var logItem = new ToolStripMenuItem(Loc.T("Open log"));
        logItem.Click += (_, _) => OpenLog();

        var exitItem = new ToolStripMenuItem(Loc.T("Exit"));
        exitItem.Click += (_, _) => ExitThread();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            _toggleItem,
            settingsItem,
            new ToolStripSeparator(),
            _enforceItem,
            _overlayItem,
            _pushToTalkItem,
            _startupItem,
            logItem,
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
        ApplySnapshot(_coordinator.Snapshot);
        _suppressSound = false;

        SingleInstanceIpc.StartServer(HandleCommand);
        StartRemoteServer();

        _log.Info($"Tacita started. Settings: {_store.FilePath}");
    }

    // Opens the microphone like a normal exit; disposing twice is harmless.
    private void OnSessionEnded(object sender, SessionEndedEventArgs e) => _coordinator.Dispose();

    protected override void ExitThreadCore()
    {
        if (!_exiting)
        {
            _exiting = true;
            SystemEvents.SessionEnded -= OnSessionEnded;
            _recheck.Dispose();
            _tray.Visible = false;

            _remote?.Dispose();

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

        // One key taken by another program must not disable the others.
        var allRegistered = _hotkey.TryRegister(bindings, out var failure, keepWorking: true);
        if (_hotkey.RegisteredBinding is { } primary)
        {
            _log.Info($"Hotkeys registered: {string.Join(", ", _hotkey.RegisteredBindings)}.");
            UpdateHotkeyDisplay(primary);
        }
        else
        {
            _toggleItem.ShortcutKeyDisplayString = Loc.T("(unavailable)");
        }

        if (allRegistered)
        {
            return;
        }

        _log.Warn(failure);
        Notify("Tacita", Loc.F("{0} Open Settings to choose another one.", failure), ToolTipIcon.Warning);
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
        var display = IsPushToTalk ? Loc.F("{0} (hold)", binding) : binding.ToString();
        if (_hotkey.RegisteredBindings.Count > 1)
        {
            display += Loc.F(" +{0} more", _hotkey.RegisteredBindings.Count - 1);
        }
        _toggleItem.ShortcutKeyDisplayString = display;
    }

    private void OpenSettings()
    {
        if (_settingsOpen)
        {
            if (Application.OpenForms.OfType<SettingsForm>().FirstOrDefault() is { } open)
            {
                if (open.WindowState == FormWindowState.Minimized)
                {
                    open.WindowState = FormWindowState.Normal;
                }

                open.Activate();
            }

            return;
        }

        _settingsOpen = true;
        // The dialog shows these too; saving it would undo a change made here in the meantime.
        SetTrayOptionsEnabled(false);
        try
        {
            ShowSettingsDialog();
        }
        catch (Exception ex)
        {
            // Without this a failure while building the dialog is swallowed and the window simply never appears.
            _log.Error("Could not open the settings.", ex);
            MessageBox.Show(Loc.F("The settings could not be opened:\n\n{0}", ex.Message), "Tacita", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _settingsOpen = false;
            SetTrayOptionsEnabled(true);
        }

        if (_restartRequested)
        {
            Restart();
        }
    }

    private void SetTrayOptionsEnabled(bool enabled)
    {
        foreach (var item in new[] { _enforceItem, _overlayItem, _pushToTalkItem, _startupItem })
        {
            item.Enabled = enabled;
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
            _settings.KeepOverlay,
            _settings.OverlayPosition,
            _settings.OverlayX,
            _settings.OverlayY,
            _settings.OverlayAnchor,
            _settings.StartupState,
            _factory.GetCaptureDevices(),
            Autostart.IsEnabled(),
            _settings.Remote);

        // Save applies the settings and keeps the dialog open; Close just leaves.
        form.Saved += (_, _) => ApplySettings(form);
        form.ShowDialog();
    }

    private void ApplySettings(SettingsForm form)
    {
        var modeChanged = !string.Equals(_settings.Mode, form.Mode, StringComparison.OrdinalIgnoreCase);
        _settings.Mode = form.Mode;
        _settings.EnforceMute = form.EnforceMute;
        _coordinator.EnforceMute = form.EnforceMute;
        _enforceItem.Checked = form.EnforceMute;
        _overlayItem.Checked = form.ShowOverlay;
        _settings.PlaySound = form.PlaySound;
        _settings.SoundStyle = form.SoundStyle;
        _settings.SoundVolume = form.SoundVolume;
        _tones.Volume = form.SoundVolume;
        _settings.ShowOverlay = form.ShowOverlay;
        _settings.OverlayPosition = form.OverlayPosition;
        _settings.OverlayX = form.OverlayX;
        _settings.OverlayY = form.OverlayY;
        _settings.OverlayAnchor = form.OverlayAnchor;
        _settings.KeepOverlay = form.KeepOverlay;
        UpdateOverlay(_coordinator.Snapshot.Effective, changed: false);
        _settings.StartupState = form.StartupState;
        _settings.CustomMuteSound = form.CustomMuteSound;
        _settings.CustomUnmuteSound = form.CustomUnmuteSound;

        var deviceChanged = !string.Equals(_settings.DeviceId, form.DeviceId, StringComparison.OrdinalIgnoreCase);
        if (deviceChanged)
        {
            _settings.DeviceId = form.DeviceId;
            _factory.SetPreferredDevice(_settings.DeviceId);
            _coordinator.OnDeviceChanged();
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
                _toggleItem.Text = Loc.T("Toggle mute (manual)");
            }
            else
            {
                _log.Info("Push-to-talk disabled; the hotkey toggles the microphone again.");
                _toggleItem.Text = Loc.T("Toggle mute");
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
                Notify(Loc.T("Hotkey not registered"), Loc.F("{0} The previous hotkeys stay active.", error), ToolTipIcon.Warning);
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
            Notify("Tacita", Loc.T("Could not change the autostart entry. See the log."), ToolTipIcon.Error);
        }

        _startupItem.Checked = Autostart.IsEnabled();

        var remoteChanged = !_settings.Remote.SameAs(form.Remote);
        _settings.Remote = form.Remote;
        _store.Save(_settings);

        // The server is only ever created at startup, so a change needs a restart. That also means
        // a fresh start never has the network part running unless it was switched on beforehand.
        var remoteRunning = _remote is not null;
        if (remoteChanged && (remoteRunning || _settings.Remote.Enabled)
            && MessageBox.Show(
                form,
                Loc.T("Tacita has to restart to apply the remote control settings. Restart now?"),
                "Tacita",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _restartRequested = true;
            form.Close();
        }
    }

    /// <summary>Runs a command from the command line pipe and returns the state as the reply line.</summary>
    private string HandleCommand(RemoteAction action)
    {
        if (action != RemoteAction.Status)
        {
            RunRemote(action);
        }

        return _micState switch
        {
            MicState.Muted => "muted",
            MicState.Unmuted => "unmuted",
            _ => "unknown",
        };
    }

    private void RunRemote(RemoteAction action) => _ui.Post(() =>
    {
        switch (action)
        {
            case RemoteAction.Mute:
                _coordinator.SetMuted(true);
                break;
            case RemoteAction.Unmute:
                _coordinator.SetMuted(false);
                break;
            case RemoteAction.Toggle:
                _coordinator.Toggle();
                break;
        }
    });

    private void StartRemoteServer()
    {
        if (!_settings.Remote.Enabled)
        {
            return;
        }

        try
        {
            var server = new RemoteServer(_settings.Remote, () => _micState, RunRemote, _log);
            server.Start();
            _remote = server;
            _log.Info($"Remote control listening ({server.Description}).");
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or ArgumentException)
        {
            _log.Error($"Remote control could not start on port {_settings.Remote.Port}.", ex);
            Notify(Loc.T("Remote control not started"), Loc.F("Port {0} is not available. Pick another one in the settings.", _settings.Remote.Port), ToolTipIcon.Warning);
        }
    }

    private void Restart()
    {
        try
        {
            // The new copy waits for this process to release the single-instance mutex.
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--restart") { UseShellExecute = false });
            // The new copy takes over in a moment; opening the microphone in between would be heard in a call.
            _coordinator.UnmuteOnDispose = false;
            ExitThread();
        }
        catch (Exception ex)
        {
            _log.Error("Could not restart Tacita.", ex);
            Notify("Tacita", Loc.T("Could not restart. Please close and start Tacita again."), ToolTipIcon.Error);
        }
    }

    private void ApplySnapshot(MuteSnapshot snapshot)
    {
        _micState = snapshot.Effective;
        _tray.Icon = snapshot.Effective switch
        {
            MicState.Muted => TrayIcons.Muted,
            MicState.Unknown => TrayIcons.Unknown,
            _ => TrayIcons.Active,
        };

        var state = snapshot.Effective switch
        {
            MicState.Muted => Loc.T("muted"),
            MicState.Unknown => Loc.T("state unknown"),
            _ => Loc.T("open"),
        };

        var device = string.IsNullOrWhiteSpace(snapshot.DeviceName) ? string.Empty : $" - {snapshot.DeviceName}";
        var status = Loc.F("Microphone {0}{1}", state, device);
        _statusItem.Text = snapshot.HasError ? Loc.F("{0} (error, see log)", status) : status;
        _tray.Text = Truncate($"Tacita: {status}", MaxTooltipLength);

        if (snapshot.Effective == MicState.Unknown)
        {
            UpdateOverlay(snapshot.Effective, changed: false);
            return;
        }

        var previous = _lastAudibleState;
        _lastAudibleState = snapshot.Effective;
        RememberState(snapshot.Effective == MicState.Muted);

        var unmuted = snapshot.Effective != MicState.Muted;
        var changed = !_suppressSound && snapshot.Effective != previous && (!unmuted || previous == MicState.Muted);
        UpdateOverlay(snapshot.Effective, changed);

        if (changed && _settings.PlaySound)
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
    }

    private void UpdateOverlay(MicState state, bool changed)
    {
        var stay = _settings.ShowOverlay && _settings.KeepOverlay && state == MicState.Muted;
        if (stay || (changed && _settings.ShowOverlay))
        {
            _overlay ??= new MuteOverlay();
            _overlay.ShowState(state, _settings.OverlayPosition, _settings.OverlayX, _settings.OverlayY, _settings.OverlayAnchor, stay);
        }
        else if (_overlay?.Pinned == true)
        {
            _overlay.Unpin();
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
            _toggleItem.Text = Loc.T("Toggle mute (manual)");
        }
        else
        {
            _log.Info("Push-to-talk disabled; the hotkey toggles the microphone again.");
            _toggleItem.Text = Loc.T("Toggle mute");
        }

        if (_hotkey.RegisteredBinding is { } primary)
        {
            UpdateHotkeyDisplay(primary); // adds or removes "(hold)"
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
            Notify("Tacita", Loc.T("Could not change the autostart entry. See the log."), ToolTipIcon.Error);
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
