using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>Horizontal 0 to 100 slider drawn with the app theme; the native TrackBar stays white in dark mode.</summary>
internal sealed class FlatSlider : Control
{
    private const int ThumbSize = 16;
    private readonly Theme _theme;
    private int _value;
    private bool _dragging;

    public FlatSlider(Theme theme, int height, int value)
    {
        _theme = theme;
        FixedHeight = height;
        Height = height;
        _value = Math.Clamp(value, 0, 100);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    public int FixedHeight { get; }

    public event EventHandler? ValueChanged;

    public int Value
    {
        get => _value;
        set
        {
            var next = Math.Clamp(value, 0, 100);
            if (next == _value)
            {
                return;
            }

            _value = next;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new Accessible(this);

    public override Size GetPreferredSize(Size proposedSize) => new(Math.Max(120, proposedSize.Width), FixedHeight);

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Down: Value -= 5; break;
            case Keys.Right or Keys.Up: Value += 5; break;
            case Keys.Home: Value = 0; break;
            case Keys.End: Value = 100; break;
            default: base.OnKeyDown(e); return;
        }

        e.Handled = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _dragging = true;
            Capture = true;
            SetFromX(e.X);
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            SetFromX(e.X);
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        Capture = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Same as FlatCombo: only reached while the slider has focus.
        if (Enabled)
        {
            Value += e.Delta > 0 ? 5 : -5;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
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
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? _theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var left = ThumbSize / 2;
        var width = Width - ThumbSize;
        var cy = Height / 2;
        var x = left + (int)Math.Round(width * _value / 100.0);

        using (var track = new SolidBrush(_theme.Border))
        {
            g.FillRectangle(track, left, cy - 2, width, 4);
        }

        using (var filled = new SolidBrush(Enabled ? _theme.Accent : _theme.Disabled))
        {
            g.FillRectangle(filled, left, cy - 2, x - left, 4);
        }

        var thumb = new Rectangle(x - (ThumbSize / 2), cy - (ThumbSize / 2), ThumbSize, ThumbSize);
        using var thumbFill = new SolidBrush(Enabled ? _theme.Accent : _theme.Disabled);
        using var ring = new Pen(Focused ? _theme.Text : _theme.Card, 2f);
        g.FillEllipse(thumbFill, thumb);
        g.DrawEllipse(ring, thumb);
    }

    /// <summary>Tells screen readers what this is and how loud it is set.</summary>
    private sealed class Accessible(FlatSlider owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.Slider;

        public override string? Value => $"{owner._value} %";
    }

    private void SetFromX(int x) =>
        Value = (int)Math.Round((x - (ThumbSize / 2.0)) * 100.0 / Math.Max(1, Width - ThumbSize));
}
