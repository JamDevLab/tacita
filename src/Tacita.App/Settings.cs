namespace Tacita.App;

internal sealed class Settings
{
    /// <summary>Each press toggles the microphone.</summary>
    public const string ModeToggle = "toggle";

    /// <summary>The microphone is muted while idle and open only while the hotkey is held.</summary>
    public const string ModePushToTalk = "pushToTalk";

    public string Hotkey { get; set; } = "Ctrl+Alt+M";

    public string Mode { get; set; } = ModeToggle;

    public bool EnforceMute { get; set; } = true;

    public bool PlaySound { get; set; } = true;

    public string SoundStyle { get; set; } = FeedbackTone.StyleTone;
}
