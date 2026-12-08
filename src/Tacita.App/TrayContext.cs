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
    private bool _exiting;

    public TrayContext(FileLog log)
    {
        _log = log;
        _store = new SettingsStore(log);
        _settings = _store.Load();
        _ui = new UiDispatcher();

        _factory = new SoundEndpointTargetFactory(log);
        _coordinator = new MuteCoordinator(
            _factory,
            log,
            new MuteCoordinatorOptions { EnforceMute = _settings.EnforceMute });

        _coordinator.Changed += (_, snapshot) => _ui.Post(() => ApplySnapshot(snapshot));
        _factory.VolumeChanged += (_, _) => _ui.Post(_coordinator.OnExternalChange);
        _factory.DeviceChanged += (_, _) => _ui.Post(_coordinator.OnDeviceChanged);

        _statusItem = new ToolStripMenuItem { Enabled = false };

        _toggleItem = new ToolStripMenuItem("Toggle mute");
        _toggleItem.Click += (_, _) => _coordinator.Toggle();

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

        _hotkey = new HotkeyWindow();
        _hotkey.Pressed += (_, _) => _coordinator.Toggle();
        RegisterHotkey();

        _coordinator.Start();
        ApplySnapshot(_coordinator.Snapshot);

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
            _log.Info("Tacita stopped.");
        }

        base.ExitThreadCore();
    }

    private void OnTrayMouseUp(object? sender, MouseEventArgs e)
    {
        // e.Clicks == 1 avoids toggling twice on a double click.
        if (e.Button == MouseButtons.Left && e.Clicks == 1)
        {
            _coordinator.Toggle();
        }
    }

    private void RegisterHotkey()
    {
        if (!HotkeyBinding.TryParse(_settings.Hotkey, out var binding, out var error))
        {
            _log.Warn($"Invalid hotkey '{_settings.Hotkey}': {error} Falling back to {HotkeyBinding.Default}.");
            binding = HotkeyBinding.Default;
            _settings.Hotkey = binding.ToString();
            _store.Save(_settings);
        }

        if (_hotkey.TryRegister(binding))
        {
            _toggleItem.ShortcutKeyDisplayString = binding.ToString();
            _log.Info($"Hotkey registered: {binding}.");
            return;
        }

        _toggleItem.ShortcutKeyDisplayString = "(unavailable)";
        _log.Warn($"Hotkey {binding} could not be registered; it is probably used by another program.");
        Notify("Tacita", $"The hotkey {binding} is already in use. Use the tray icon instead.", ToolTipIcon.Warning);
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
