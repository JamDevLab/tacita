using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Drop-down list drawn with the app theme (rounded border, chevron, themed popup). The native
/// ComboBox cannot be themed properly: it keeps a white frame in dark mode.
/// </summary>
internal sealed class FlatCombo : Control
{
    private readonly Theme _theme;
    private readonly List<string> _items = new();
    private readonly ToolStripDropDown _drop = new();
    private readonly ListBox _list;
    private int _selected = -1;
    private int _hot = -1;
    private bool _hover;

    public FlatCombo(Theme theme, int height)
    {
        _theme = theme;
        FixedHeight = height;
        Items = new ItemList(this);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick,
            true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Height = height;

        _list = new ListBox
        {
            BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed,
            IntegralHeight = false,
            BackColor = theme.Input,
            ForeColor = theme.Text,
        };
        _list.DrawItem += DrawListItem;
        _list.MouseMove += (_, e) =>
        {
            var index = _list.IndexFromPoint(e.Location);
            if (index != _hot)
            {
                _hot = index;
                _list.Invalidate();
            }
        };
        _list.MouseUp += (_, e) =>
        {
            var index = _list.IndexFromPoint(e.Location);
            if (index >= 0 && e.Button == MouseButtons.Left)
            {
                SelectedIndex = index;
                _drop.Close();
            }
        };

        var host = new ToolStripControlHost(_list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false };
        _drop.Items.Add(host);
        _drop.Padding = Padding.Empty;
        _drop.BackColor = theme.Input;
        _drop.Renderer = new PopupRenderer(theme);
        _drop.Closed += (_, _) => Invalidate();
    }

    public int FixedHeight { get; }

    public ItemList Items { get; }

    public event EventHandler? SelectedIndexChanged;

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            var next = _items.Count == 0 ? -1 : Math.Clamp(value, -1, _items.Count - 1);
            if (next == _selected)
            {
                return;
            }

            _selected = next;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new Accessible(this);

    public override Size GetPreferredSize(Size proposedSize) => new(Math.Max(120, proposedSize.Width), FixedHeight);

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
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
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left && Enabled)
        {
            // A click that closed the popup (it auto-closes on mouse down outside) must not reopen it.
            if (_drop.Visible)
            {
                _drop.Close();
            }
            else
            {
                Open();
            }
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // WinForms only delivers the wheel to the focused control, so scrolling the dialog does not
        // change a setting by accident; with the combo focused the wheel steps through the entries.
        if (Enabled && !_drop.Visible)
        {
            SelectedIndex += e.Delta > 0 ? -1 : 1;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down when e.Alt:
            case Keys.F4:
            case Keys.Space:
                Open();
                break;
            case Keys.Down:
                SelectedIndex++;
                break;
            case Keys.Up:
                SelectedIndex--;
                break;
            case Keys.Home:
                SelectedIndex = 0;
                break;
            case Keys.End:
                SelectedIndex = _items.Count - 1;
                break;
            default:
                base.OnKeyDown(e);
                return;
        }

        e.Handled = true;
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

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        var border = !Enabled ? _theme.Border
            : Focused || _drop.Visible ? _theme.Accent
            : _hover ? _theme.Subtle : _theme.Border;
        using (var path = MuteOverlay.RoundedRect(bounds, 8))
        using (var fill = new SolidBrush(Enabled ? _theme.Input : _theme.Card))
        using (var pen = new Pen(border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        var text = _selected >= 0 ? _items[_selected] : string.Empty;
        TextRenderer.DrawText(
            g, text, Font, new Rectangle(10, 0, Width - 34, Height), Enabled ? _theme.Text : _theme.Disabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var cx = Width - 17;
        var cy = Height / 2;
        using var chevron = new Pen(Enabled ? _theme.Subtle : _theme.Disabled, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLines(chevron, new[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _drop.Dispose();
            _list.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Open()
    {
        if (_items.Count == 0)
        {
            return;
        }

        var rows = Math.Min(_items.Count, 10);
        _list.ItemHeight = Math.Max(24, FixedHeight - 4);
        _list.Items.Clear();
        _list.Items.AddRange(_items.ToArray());
        _list.SelectedIndex = _selected;
        _hot = _selected;
        var size = new Size(Width, (rows * _list.ItemHeight) + 2);
        _list.Size = size;
        _drop.Items[0].Size = size;
        _drop.Size = size;
        _drop.Show(this, new Point(0, Height + 2));
        Invalidate();
    }

    private void DrawListItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var g = e.Graphics;
        using (var back = new SolidBrush(e.Index == _hot ? _theme.Hover : _theme.Input))
        {
            g.FillRectangle(back, e.Bounds);
        }

        var chosen = e.Index == _selected;
        TextRenderer.DrawText(
            g, _items[e.Index], Font, new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height),
            chosen ? _theme.Accent : _theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    /// <summary>Tells screen readers what this is and which entry is chosen.</summary>
    private sealed class Accessible(FlatCombo owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.ComboBox;

        public override string? Value => owner._selected >= 0 ? owner._items[owner._selected] : string.Empty;
    }

    /// <summary>Just enough of ComboBox.ObjectCollection for the settings dialog.</summary>
    internal sealed class ItemList
    {
        private readonly FlatCombo _owner;

        public ItemList(FlatCombo owner) => _owner = owner;

        public void Add(object item)
        {
            _owner._items.Add(item.ToString() ?? string.Empty);
            _owner.Invalidate();
        }

        public void AddRange(object[] items)
        {
            foreach (var item in items)
            {
                Add(item);
            }
        }
    }

    private sealed class PopupRenderer : ToolStripProfessionalRenderer
    {
        private readonly Theme _theme;

        public PopupRenderer(Theme theme)
            : base(new ProfessionalColorTable { UseSystemColors = false })
        {
            _theme = theme;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var fill = new SolidBrush(_theme.Input);
            e.Graphics.FillRectangle(fill, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(_theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }
}
