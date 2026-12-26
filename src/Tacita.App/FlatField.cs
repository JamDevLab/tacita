using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Single-line text field with a rounded themed border and the same height as the buttons.
/// A native TextBox cannot be given a fixed height, which made rows look uneven.
/// </summary>
internal sealed class FlatField : Control
{
    private readonly Theme _theme;
    private readonly TextBox _box;
    private bool _focused;

    public FlatField(Theme theme, int height, string text = "")
    {
        _theme = theme;
        FixedHeight = height;
        TabStop = false; // the inner box takes the focus; otherwise Tab stops here twice
        // The inner box must exist before the first resize: setting Height runs OnLayout, which uses it.
        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = theme.Input,
            ForeColor = theme.Text,
            Text = text,
        };
        _box.Enter += (_, e) =>
        {
            _focused = true;
            Invalidate();
            OnEnter(e);
        };
        _box.Leave += (_, e) =>
        {
            _focused = false;
            Invalidate();
            OnLeave(e);
        };
        _box.KeyDown += (_, e) => OnKeyDown(e);
        _box.KeyPress += (_, e) => OnKeyPress(e);
        Controls.Add(_box);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        Height = height;
    }

    public int FixedHeight { get; }

    public bool ReadOnly
    {
        get => _box.ReadOnly;
        set
        {
            _box.ReadOnly = value;
            _box.BackColor = _theme.Input;
        }
    }

    public int MaxLength
    {
        get => _box.MaxLength;
        set => _box.MaxLength = value;
    }

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _box.Text;
        set => _box.Text = value;
    }

    public override Color ForeColor
    {
        get => _box.ForeColor;
        set => _box.ForeColor = value;
    }

    public override Size GetPreferredSize(Size proposedSize) => new(Math.Max(60, proposedSize.Width), FixedHeight);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _box.AccessibleName = AccessibleName; // screen readers see the inner box
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        _box.Font = Font;
        _box.Width = Math.Max(10, Width - 20);
        _box.Location = new Point(10, Math.Max(0, (Height - _box.Height) / 2));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _box.Focus();
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? _theme.Card);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = MuteOverlay.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(_theme.Input);
        using var pen = new Pen(_focused ? _theme.Accent : _theme.Border);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}
