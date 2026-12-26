using System.Drawing;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Draggable stand-in for the on-screen notice. The user drags it where the notice should
/// appear; double click or Enter keeps the place, Esc cancels. The result is stored as a
/// fraction of the screen's work area, so it survives resolution and DPI changes.
/// </summary>
internal sealed class OverlayPlacer : Form
{
    private const int WmNcHitTest = 0x84;
    private const int WmNcLButtonDblClk = 0xA3;
    private const int HtCaption = 2;

    private static string Text0 => Loc.T("Drag me, double-click to save");
    private readonly Font _font = new("Segoe UI Semibold", 13f);

    private readonly string _anchor;

    public OverlayPlacer(double x, double y, string anchor)
    {
        _anchor = anchor;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        KeyPreview = true;
        BackColor = Color.FromArgb(24, 26, 27);
        DoubleBuffered = true;
        Size = new Size(TextRenderer.MeasureText(Text0, _font).Width + 66, 48);
        using (var path = MuteOverlay.RoundedRect(new Rectangle(Point.Empty, Size), 24))
        {
            Region = new Region(path);
        }

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(
            Math.Clamp(MuteOverlay.LeftFor(anchor, area.Left + (int)(x * area.Width), Width), area.Left, Math.Max(area.Left, area.Right - Width)),
            Math.Clamp(area.Top + (int)(y * area.Height) - (Height / 2), area.Top, Math.Max(area.Top, area.Bottom - Height)));
    }

    public double X { get; private set; }

    public double Y { get; private set; }

    protected override void OnPaint(PaintEventArgs e) =>
        MuteOverlay.DrawPill(e.Graphics, Size, Text0, Color.FromArgb(61, 220, 151), _font);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            Accept();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
        }

        base.OnKeyDown(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmNcHitTest)
        {
            // Treat the whole pill as a title bar: Windows then does the dragging for us.
            m.Result = (IntPtr)HtCaption;
            return;
        }

        if (m.Msg == WmNcLButtonDblClk)
        {
            Accept();
            return;
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _font.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Accept()
    {
        var area = Screen.FromControl(this).WorkingArea;
        X = Math.Clamp((MuteOverlay.AnchorPoint(_anchor, Left, Width) - area.Left) / area.Width, 0, 1);
        Y = Math.Clamp(((Top + (Height / 2.0)) - area.Top) / area.Height, 0, 1);
        DialogResult = DialogResult.OK;
    }
}
