using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Small pill that shows "Microphone muted / on" for a moment. It never takes focus and lets
/// mouse clicks pass through, so it cannot get in the way of a game or a call.
/// Does not appear above exclusive-fullscreen games (borderless windowed is fine).
/// </summary>
internal sealed class MuteOverlay : Form
{
    private const int WsExTransparent = 0x20;
    private const int WsExToolWindow = 0x80;
    private const int WsExNoActivate = 0x08000000;

    private const int VisibleMs = 1100;
    private const int FadeStepMs = 25;
    private const double FadeStep = 0.1;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = FadeStepMs };
    private readonly Font _font = new("Segoe UI Semibold", 13f);
    private string _text = string.Empty;
    private Color _dot = Color.White;
    private DateTime _fadeStart;

    public MuteOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(24, 26, 27);
        DoubleBuffered = true;
        Opacity = 0;
        _timer.Tick += (_, _) => OnTick();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExTransparent | WsExToolWindow | WsExNoActivate;
            return cp;
        }
    }

    /// <summary>Shows the notice on the screen that holds the mouse cursor.</summary>
    public void ShowState(MicState state)
    {
        var muted = state == MicState.Muted;
        _text = muted ? "Microphone muted" : "Microphone on";
        _dot = muted ? Color.FromArgb(255, 90, 95) : Color.FromArgb(61, 220, 151);

        var textSize = TextRenderer.MeasureText(_text, _font);
        Size = new Size(textSize.Width + 66, 48);
        using (var path = RoundedRect(new Rectangle(Point.Empty, Size), 24))
        {
            Region = new Region(path);
        }

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Left + ((area.Width - Width) / 2), area.Bottom - Height - 72);

        Opacity = 0.96;
        _fadeStart = DateTime.UtcNow.AddMilliseconds(VisibleMs);
        if (!Visible)
        {
            Show();
        }

        Invalidate();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(_dot))
        {
            e.Graphics.FillEllipse(brush, 20, (Height - 14) / 2, 14, 14);
        }

        TextRenderer.DrawText(
            e.Graphics,
            _text,
            _font,
            new Rectangle(44, 0, Width - 44, Height),
            Color.FromArgb(240, 243, 242),
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _font.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OnTick()
    {
        if (DateTime.UtcNow < _fadeStart)
        {
            return;
        }

        Opacity -= FadeStep;
        if (Opacity <= 0.02)
        {
            _timer.Stop();
            Hide();
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
