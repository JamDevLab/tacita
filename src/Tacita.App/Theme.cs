using System.Drawing;

namespace Tacita.App;

/// <summary>Colour set that follows the Windows "choose your default app mode" setting.</summary>
internal sealed record Theme(
    bool IsDark,
    Color Background,
    Color Card,
    Color Input,
    Color Text,
    Color Subtle,
    Color Border,
    Color Hover,
    Color Accent,
    Color AccentHover,
    Color OnAccent,
    Color Error)
{
    /// <summary>Text colour of disabled controls; readable on both Card and Input in either theme.</summary>
    public Color Disabled => IsDark ? Color.FromArgb(112, 120, 117) : Color.FromArgb(150, 158, 155);

    public static Theme Detect()
    {
        var light = true;
        try
        {
            var value = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                1);
            light = value is not int flag || flag != 0;
        }
        catch
        {
            // Unreadable registry: assume light.
        }

        return light ? Light : Dark;
    }

    public static Theme Light { get; } = new(
        false,
        Background: Color.FromArgb(240, 243, 242),
        Card: Color.White,
        Input: Color.FromArgb(246, 248, 247),
        Text: Color.FromArgb(24, 30, 28),
        Subtle: Color.FromArgb(98, 108, 104),
        Border: Color.FromArgb(206, 213, 210),
        Hover: Color.FromArgb(228, 234, 232),
        Accent: Color.FromArgb(14, 125, 82), // 4.5:1 or more on every light background
        AccentHover: Color.FromArgb(10, 104, 68),
        OnAccent: Color.White,
        Error: Color.FromArgb(192, 48, 54));

    public static Theme Dark { get; } = new(
        true,
        Background: Color.FromArgb(24, 26, 27),
        Card: Color.FromArgb(34, 37, 39),
        Input: Color.FromArgb(22, 24, 25),
        Text: Color.FromArgb(234, 238, 236),
        Subtle: Color.FromArgb(150, 160, 156),
        Border: Color.FromArgb(62, 67, 65),
        Hover: Color.FromArgb(48, 53, 51),
        Accent: Color.FromArgb(61, 220, 151),
        AccentHover: Color.FromArgb(90, 235, 175),
        OnAccent: Color.FromArgb(13, 23, 20),
        Error: Color.FromArgb(255, 110, 115));
}
