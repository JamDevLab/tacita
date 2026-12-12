using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>A table layout that paints itself as a rounded card with a thin border.</summary>
internal sealed class RoundedCard : TableLayoutPanel
{
    private readonly Theme _theme;

    public RoundedCard(Theme theme)
    {
        _theme = theme;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = theme.Card;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Corners show the window colour, the body the card colour. Children sit inside the
        // padding, so they never cover the rounded corners.
        e.Graphics.Clear(Parent?.BackColor ?? _theme.Background);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = MuteOverlay.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 10);
        using var fill = new SolidBrush(_theme.Card);
        using var pen = new Pen(_theme.Border);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}
