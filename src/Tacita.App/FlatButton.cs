using System.Drawing;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Owner-drawn flat button. The stock Button ignores ForeColor when disabled and draws dark grey
/// text, which is unreadable on dark backgrounds, so the whole button is painted here.
/// </summary>
internal sealed class FlatButton : Button
{
    private readonly Theme _theme;
    private readonly bool _primary;
    private bool _hover;
    private bool _pressed;

    public FlatButton(string text, Theme theme, bool primary = false)
    {
        _theme = theme;
        _primary = primary;
        Text = text;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(80, 0);
        Padding = new Padding(8, 0, 8, 0);
        Margin = new Padding(0);
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    /// <summary>Fixed height in pixels, so buttons line up with the combo boxes and text boxes next to them. 0 = by text.</summary>
    public int FixedHeight { get; set; }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        return new Size(Math.Max(size.Width, MinimumSize.Width), FixedHeight > 0 ? FixedHeight : Math.Max(size.Height, 30));
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color fill;
        Color border;
        Color text;

        if (!Enabled)
        {
            fill = _theme.Card;
            border = _theme.Border;
            text = _theme.Disabled;
        }
        else if (_primary)
        {
            fill = _hover || _pressed ? _theme.AccentHover : _theme.Accent;
            border = fill;
            text = _theme.OnAccent;
        }
        else
        {
            fill = _pressed ? _theme.Border : (_hover ? _theme.Hover : _theme.Input);
            border = _theme.Border;
            text = _theme.Text;
        }

        e.Graphics.Clear(Parent?.BackColor ?? _theme.Card);

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var path = MuteOverlay.RoundedRect(bounds, 8))
        using (var fillBrush = new SolidBrush(fill))
        using (var pen = new Pen(Focused && Enabled ? (_primary ? _theme.Text : _theme.Accent) : border))
        {
            e.Graphics.FillPath(fillBrush, path);
            e.Graphics.DrawPath(pen, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
