using System.Text.Json;
using Tacita.Core;

namespace Tacita.App;

/// <summary>Stores settings in %APPDATA%\Tacita\settings.json, never next to the exe.</summary>
internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private readonly ITacitaLog _log;
    private bool _copyPending;

    public SettingsStore(ITacitaLog log)
    {
        _log = log;
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tacita");
        Directory.CreateDirectory(directory);
        FilePath = Path.Combine(directory, "settings.json");
    }

    public string FilePath { get; }

    public Settings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return Fresh();
            }

            var json = ReadFile();
            var settings = JsonSerializer.Deserialize<Settings>(json, JsonOptions) ?? new Settings();

            settings.Hotkeys?.RemoveAll(string.IsNullOrWhiteSpace);
            if (settings.Hotkeys == null || settings.Hotkeys.Count == 0)
            {
                settings.Hotkeys = new List<string> { HotkeyBinding.Default.ToString() };
            }

            if (!string.Equals(settings.Mode, Settings.ModePushToTalk, StringComparison.OrdinalIgnoreCase))
            {
                settings.Mode = Settings.ModeToggle;
            }
            else
            {
                settings.Mode = Settings.ModePushToTalk;
            }

            if (settings.StartupState is not (Settings.StartMuted or Settings.StartUnmuted))
            {
                settings.StartupState = Settings.StartLast;
            }

            settings.SoundStyle = FeedbackTone.Normalize(settings.SoundStyle);
            settings.OverlayX = Math.Clamp(settings.OverlayX, 0, 1);
            settings.OverlayY = Math.Clamp(settings.OverlayY, 0, 1);
            settings.OverlayPosition = MuteOverlay.NormalizePosition(settings.OverlayPosition);
            settings.OverlayAnchor = MuteOverlay.NormalizeAnchor(settings.OverlayAnchor);
            settings.SoundVolume = Math.Clamp(settings.SoundVolume, 0, 100);

            settings.Remote ??= new RemoteSettings();
            settings.Remote.Port = Math.Clamp(settings.Remote.Port, 1024, 65535);
            if (settings.Remote.Token is not { Length: >= 16 })
            {
                // A token exists from the first start on, so the settings dialog can show it before remote control is ever enabled.
                settings.Remote.Token = RemoteApi.NewToken();
                Save(settings);
            }

            return settings;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _log.Warn($"Could not read settings, using defaults: {ex.Message}");
            _copyPending = true;
            KeepCopy();
            return Fresh();
        }
    }

    /// <summary>A virus scanner or backup holds the file only briefly; giving up at once would mean running on defaults.</summary>
    private string ReadFile()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllText(FilePath);
            }
            catch (IOException) when (attempt < 5)
            {
                Thread.Sleep(100);
            }
        }
    }

    private static Settings Fresh()
    {
        var fresh = new Settings();
        fresh.Remote.Token = RemoteApi.NewToken();
        return fresh;
    }

    /// <summary>The next save replaces the unreadable file, so keep it for repair.</summary>
    private void KeepCopy()
    {
        try
        {
            File.Copy(FilePath, FilePath + ".broken", overwrite: true);
            _copyPending = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warn($"Could not keep a copy of the settings: {ex.Message}");
        }
    }

    public void Save(Settings settings)
    {
        if (_copyPending && File.Exists(FilePath))
        {
            // The file was locked at start (virus scanner, backup). Never replace it with defaults unseen.
            KeepCopy();
            if (_copyPending)
            {
                _log.Warn("Settings not saved: the existing file can be neither read nor copied.");
                return;
            }
        }

        try
        {
            // Write next to it and swap, so a crash never leaves half a file.
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error("Could not save settings.", ex);
        }
    }
}
