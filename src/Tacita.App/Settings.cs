namespace Tacita.App;

internal sealed class Settings
{
    public string Hotkey { get; set; } = "Ctrl+Alt+M";

    public bool EnforceMute { get; set; } = true;

    public bool PlaySound { get; set; } = true;
}
