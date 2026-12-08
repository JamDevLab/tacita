using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>Tray icons are drawn at runtime, so the build has no binary assets to lose.</summary>
internal static class TrayIcons
{
    public static Icon Active { get; } = Create(Color.FromArgb(52, 168, 83), muted: false);

    public static Icon Muted { get; } = Create(Color.FromArgb(217, 48, 37), muted: true);

    public static Icon Unknown { get; } = Create(Color.FromArgb(95, 99, 104), muted: true);

    private static Icon Create(Color background, bool muted)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var backgroundBrush = new SolidBrush(background);
            graphics.FillEllipse(backgroundBrush, 1f, 1f, 30f, 30f);

            using var white = new SolidBrush(Color.White);
            using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

            graphics.FillEllipse(white, 12f, 5f, 8f, 13f);
            graphics.DrawArc(pen, 8f, 9f, 16f, 13f, 0f, 180f);
            graphics.DrawLine(pen, 16f, 22f, 16f, 25f);
            graphics.DrawLine(pen, 12f, 26f, 20f, 26f);

            if (muted)
            {
                using var slash = new Pen(Color.White, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                graphics.DrawLine(slash, 8f, 8f, 24f, 24f);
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
}
