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
                return new Settings();
            }

            var json = File.ReadAllText(FilePath);
            var settings = JsonSerializer.Deserialize<Settings>(json, JsonOptions) ?? new Settings();
            if (string.IsNullOrWhiteSpace(settings.Hotkey))
            {
                settings.Hotkey = HotkeyBinding.Default.ToString();
            }

            return settings;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _log.Warn($"Could not read settings, using defaults: {ex.Message}");
            return new Settings();
        }
    }

    public void Save(Settings settings)
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error("Could not save settings.", ex);
        }
    }
}
