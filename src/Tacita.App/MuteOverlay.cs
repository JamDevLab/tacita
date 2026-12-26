using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Small pill that shows "Microphone muted / on" for a moment, or stays while muted if asked to. It never takes focus and lets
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
    public const string DefaultPosition = "topLeft";

    public static readonly (string Id, string Label)[] Positions =
    {
        ("bottom", "Bottom centre"),
        ("top", "Top centre"),
        ("center", "Centre"),
        ("bottomLeft", "Bottom left"),
        ("bottomRight", "Bottom right"),
        ("topLeft", "Top left"),
        ("topRight", "Top right"),
        ("custom", "Custom (placed by you)"),
    };

    /// <summary>Which edge of the notice sits at the custom point. Text of different length then grows away from that edge.</summary>
    public static readonly (string Id, string Label)[] Anchors =
    {
        ("left", "Left edge"),
        ("center", "Centre"),
        ("right", "Right edge"),
    };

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

    public static string NormalizePosition(string? id) =>
        Array.Find(Positions, p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)).Id ?? DefaultPosition;

    public static string NormalizeAnchor(string? id) =>
        Array.Find(Anchors, a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase)).Id ?? "center";

    /// <summary>Left coordinate of a notice of <paramref name="width"/> whose anchor edge sits at <paramref name="pointX"/>.</summary>
    internal static int LeftFor(string anchor, int pointX, int width) => NormalizeAnchor(anchor) switch
    {
        "left" => pointX,
        "right" => pointX - width,
        _ => pointX - (width / 2),
    };

    /// <summary>Inverse of <see cref="LeftFor"/>: where the anchor edge is for a notice at <paramref name="left"/>.</summary>
    internal static double AnchorPoint(string anchor, int left, int width) => NormalizeAnchor(anchor) switch
    {
        "left" => left,
        "right" => left + width,
        _ => left + (width / 2.0),
    };

    /// <summary>True while the notice stays up without fading.</summary>
    public bool Pinned { get; private set; }

    public void Unpin()
    {
        Pinned = false;
        Hide();
    }

    /// <summary>Shows the notice on the screen that holds the mouse cursor.</summary>
    public void ShowState(MicState state, string position, double customX = 0.5, double customY = 0.9, string anchor = "center", bool stay = false)
    {
        Pinned = stay;
        var muted = state == MicState.Muted;
        _text = muted ? Loc.T("Microphone muted") : Loc.T("Microphone on");
        _dot = muted ? Color.FromArgb(255, 90, 95) : Color.FromArgb(61, 220, 151);

        // Resizing, re-clipping and moving on every call made fast toggling flicker, so
        // only touch the window when something about its shape actually changed.
        var textSize = TextRenderer.MeasureText(_text, _font);
        var size = new Size(textSize.Width + 66, 48);
        if (size != Size)
        {
            Size = size;
            using var path = RoundedRect(new Rectangle(Point.Empty, Size), 24);
            Region = new Region(path);
        }

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        const int margin = 72;
        var id = NormalizePosition(position);
        var x = id.EndsWith("Left", StringComparison.Ordinal) ? area.Left + margin
            : id.EndsWith("Right", StringComparison.Ordinal) ? area.Right - Width - margin
            : area.Left + ((area.Width - Width) / 2);
        var y = id.StartsWith("top", StringComparison.Ordinal) ? area.Top + margin
            : id == "center" ? area.Top + ((area.Height - Height) / 2)
            : area.Bottom - Height - margin;
        if (id == "custom")
        {
            x = LeftFor(anchor, area.Left + (int)(customX * area.Width), Width);
            y = area.Top + (int)(customY * area.Height) - (Height / 2);
            x = Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - Width));
            y = Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - Height));
        }

        var location = new Point(x, y);
        if (location != Location)
        {
            Location = location;
        }

        Opacity = 0.96;
        _fadeStart = DateTime.UtcNow.AddMilliseconds(VisibleMs);
        if (!Visible)
        {
            Show();
        }

        Invalidate();
        Update();
        if (stay)
        {
            _timer.Stop();
        }
        else
        {
            _timer.Start();
        }
    }

    protected override void OnPaint(PaintEventArgs e) => DrawPill(e.Graphics, Size, _text, _dot, _font);

    internal static void DrawPill(Graphics g, Size size, string text, Color dot, Font font)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(dot))
        {
            g.FillEllipse(brush, 20, (size.Height - 14) / 2, 14, 14);
        }

        TextRenderer.DrawText(
            g,
            text,
            font,
            new Rectangle(44, 0, size.Width - 44, size.Height),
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

    internal static GraphicsPath RoundedRect(Rectangle bounds, int radius)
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
