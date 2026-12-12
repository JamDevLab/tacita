namespace Tacita.App;

internal sealed class Settings
{
    /// <summary>Each press toggles the microphone.</summary>
    public const string ModeToggle = "toggle";

    /// <summary>The microphone is muted while idle and open only while the hotkey is held.</summary>
    public const string ModePushToTalk = "pushToTalk";

    /// <summary>List of hotkeys; the first one is the primary. Empty list falls back to Ctrl+Alt+M.</summary>
    public List<string> Hotkeys { get; set; } = new() { "Ctrl+Alt+M" };

    /// <summary>Selected microphone device ID. Empty = system default.</summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>Startup behaviour values for <see cref="StartupState"/>.</summary>
    public const string StartUnmuted = "unmuted";
    public const string StartMuted = "muted";
    public const string StartLast = "last";

    /// <summary>How the microphone should be right after Tacita starts: unmuted, muted or last.</summary>
    public string StartupState { get; set; } = StartLast;

    /// <summary>Last known state (true = muted), used by "last". Null until a state was seen.</summary>
    public bool? LastMuted { get; set; }

    public string Mode { get; set; } = ModeToggle;

    public bool EnforceMute { get; set; } = true;

    public bool PlaySound { get; set; } = true;

    /// <summary>Show a short on-screen notice when the microphone state changes.</summary>
    public bool ShowOverlay { get; set; }

    /// <summary>Where the on-screen notice appears, one of <see cref="MuteOverlay.Positions"/>.</summary>
    public string OverlayPosition { get; set; } = MuteOverlay.DefaultPosition;

    /// <summary>With position "custom": centre of the notice as a fraction (0 to 1) of the screen's work area.</summary>
    public double OverlayX { get; set; } = 0.5;

    public double OverlayY { get; set; } = 0.9;

    /// <summary>Volume of the built-in sounds, 0 to 100.</summary>
    public int SoundVolume { get; set; } = 100;

    public string SoundStyle { get; set; } = FeedbackTone.DefaultStyle;

    /// <summary>Path to custom .wav file for mute sound. Empty = built-in style.</summary>
    public string CustomMuteSound { get; set; } = string.Empty;

    /// <summary>Path to custom .wav file for unmute sound. Empty = built-in style.</summary>
    public string CustomUnmuteSound { get; set; } = string.Empty;
}
