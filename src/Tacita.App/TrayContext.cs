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
    private readonly ToolStripMenuItem _enforceItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly HotkeyWindow _hotkey;
    private readonly FeedbackTone _tones;
    private MicState _lastAudibleState = MicState.Unknown;
    private bool _suppressSound;
    private bool _exiting;

    public TrayContext(FileLog log)
    {
        _log = log;
        _store = new SettingsStore(log);
        _settings = _store.Load();
        _ui = new UiDispatcher();
        _tones = new FeedbackTone();

        _factory = new SoundEndpointTargetFactory(log);
        _coordinator = new MuteCoordinator(
            _factory,
            log,
            new MuteCoordinatorOptions { EnforceMute = _settings.EnforceMute });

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

        _startupItem = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
        _startupItem.Checked = Autostart.IsEnabled();
        _startupItem.Click += (_, _) => SetAutostart(_startupItem.Checked);

        var logItem = new ToolStripMenuItem("Open log");
        logItem.Click += (_, _) => OpenLog();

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
            _startupItem,
            logItem,
            new ToolStripSeparator(),
            exitItem,
        });

        _tray = new NotifyIcon
        {
            Icon = TrayIcons.Unknown,
            Text = "Tacita",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        _tray.MouseUp += OnTrayMouseUp;

        _hotkey = new HotkeyWindow { TrackRelease = IsPushToTalk };
        _hotkey.Pressed += (_, _) => OnHotkeyPressed();
        _hotkey.Released += (_, _) => _coordinator.EndPushToTalk();
        RegisterHotkeyAtStartup();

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

    private void OnTrayMouseUp(object? sender, MouseEventArgs e)
    {
        // e.Clicks == 1 avoids toggling twice on a double click.
        if (e.Button == MouseButtons.Left && e.Clicks == 1)
        {
            _coordinator.Toggle();
        }
    }

    private void RegisterHotkeyAtStartup()
    {
        if (!HotkeyBinding.TryParse(_settings.Hotkey, out var binding, out var error))
        {
            _log.Warn($"Invalid hotkey '{_settings.Hotkey}': {error} Falling back to {HotkeyBinding.Default}.");
            binding = HotkeyBinding.Default;
            _settings.Hotkey = binding.ToString();
            _store.Save(_settings);
        }

        if (TryApplyHotkey(binding, out var failure))
        {
            _log.Info($"Hotkey registered: {binding}.");
            return;
        }

        _toggleItem.ShortcutKeyDisplayString = "(unavailable)";
        _log.Warn(failure);
        Notify("Tacita", $"{failure} Open Settings to choose another one.", ToolTipIcon.Warning);
    }

    /// <summary>Registers a new hotkey and keeps the previous one on failure.</summary>
    private bool TryApplyHotkey(HotkeyBinding binding, out string error)
    {
        var previous = _hotkey.RegisteredBinding;

        if (_hotkey.TryRegister(binding))
        {
            UpdateHotkeyDisplay(binding);
            error = string.Empty;
            return true;
        }

        if (previous is { } old)
        {
            _hotkey.TryRegister(old);
            UpdateHotkeyDisplay(old);
        }

        error = $"The hotkey {binding} is already used by another program.";
        return false;
    }

    private void UpdateHotkeyDisplay(HotkeyBinding binding)
    {
        _toggleItem.ShortcutKeyDisplayString = IsPushToTalk ? $"{binding} (hold)" : binding.ToString();
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(
            _settings.Hotkey,
            _settings.Mode,
            _settings.EnforceMute,
            _settings.PlaySound,
            _settings.SoundStyle,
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

        if (form.Binding.ToString() != _settings.Hotkey)
        {
            if (TryApplyHotkey(form.Binding, out var error))
            {
                _settings.Hotkey = form.Binding.ToString();
                _log.Info($"Hotkey changed to {form.Binding}.");
            }
            else
            {
                _log.Warn(error);
                Notify("Hotkey not registered", $"{error} The previous hotkey stays active.", ToolTipIcon.Warning);
            }
        }
        else if (_hotkey.RegisteredBinding is { } registered)
        {
            UpdateHotkeyDisplay(registered);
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

        if (!_settings.PlaySound || _suppressSound || snapshot.Effective == previous)
        {
            return;
        }

        if (snapshot.Effective == MicState.Muted)
        {
            _tones.PlayMuted(_settings.SoundStyle);
        }
        else if (previous == MicState.Muted)
        {
            _tones.PlayUnmuted(_settings.SoundStyle);
        }
    }

    private void SetEnforcement(bool enabled)
    {
        _settings.EnforceMute = enabled;
        _coordinator.EnforceMute = enabled;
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
