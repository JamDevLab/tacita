using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Tray icons are drawn at runtime, so the build has no binary assets to lose.
/// The same mark as the application icon: an ink tile with a microphone whose colour
/// carries the state.
/// </summary>
internal static class TrayIcons
{
    private static readonly Color Ink = Color.FromArgb(13, 23, 20);
    private static readonly Color Mint = Color.FromArgb(61, 220, 151);
    private static readonly Color Red = Color.FromArgb(255, 107, 94);
    private static readonly Color Grey = Color.FromArgb(154, 160, 166);

    public static Icon Active { get; } = Create(Mint, crossed: false);

    public static Icon Muted { get; } = Create(Red, crossed: true);

    public static Icon Unknown { get; } = Create(Grey, crossed: true);

    /// <summary>The icon embedded in the exe, for windows that show one.</summary>
    public static Icon App { get; } = LoadAppIcon();

    private static Icon Create(Color glyphColor, bool crossed)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var badge = new SolidBrush(Ink);
            using var tile = RoundedRect(new RectangleF(1f, 1f, 30f, 30f), 9f);
            graphics.FillPath(badge, tile);

            using var glyph = new SolidBrush(glyphColor);
            using var pen = new Pen(glyphColor, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

            graphics.FillEllipse(glyph, 11.5f, 4.5f, 9f, 14f);
            graphics.DrawArc(pen, 7.5f, 9.5f, 17f, 14f, 0f, 180f);
            graphics.DrawLine(pen, 16f, 23.5f, 16f, 26.5f);
            graphics.DrawLine(pen, 12f, 27f, 20f, 27f);

            if (crossed)
            {
                using var slash = new Pen(glyphColor, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                graphics.DrawLine(slash, 9f, 8f, 23f, 24f);
            }
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            Win32.DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null)
                {
                    return icon;
                }
            }
        }
        catch
        {
            // Fall back to the drawn icon; a missing exe icon is not worth a crash.
        }

        return Active;
    }
}
