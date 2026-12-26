using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>Rounded themed frame around one child control, with inner padding (used for the hotkey list).</summary>
internal sealed class FlatFrame : Control
{
    private readonly Theme _theme;

    public FlatFrame(Theme theme, Control child)
    {
        _theme = theme;
        TabStop = false; // the child takes the focus
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        Padding = new Padding(10, 6, 6, 6);
        child.Dock = DockStyle.Fill;
        Controls.Add(child);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? _theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = MuteOverlay.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(_theme.Input);
        using var pen = new Pen(_theme.Border);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}
