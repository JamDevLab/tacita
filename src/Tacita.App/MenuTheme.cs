using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tacita.App;

/// <summary>Gives the tray context menu the light or dark look of the Windows app theme.</summary>
internal static class MenuTheme
{
    public static void Apply(ContextMenuStrip menu, Theme theme)
    {
        menu.Renderer = new ThemedRenderer(theme);
        menu.BackColor = theme.Card;
        menu.ForeColor = theme.Text;
        foreach (ToolStripItem item in menu.Items)
        {
            item.ForeColor = theme.Text;
            item.BackColor = theme.Card;
        }
    }

    private sealed class ThemedRenderer : ToolStripProfessionalRenderer
    {
        private readonly Theme _theme;

        public ThemedRenderer(Theme theme)
            : base(new Colors(theme))
        {
            _theme = theme;
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? _theme.Text : _theme.Subtle;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var old = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(_theme.Accent, 2f))
            {
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(r.Left + 4, r.Top + (r.Height / 2)),
                    new Point(r.Left + (r.Width / 2) - 1, r.Bottom - 5),
                    new Point(r.Right - 4, r.Top + 5),
                });
            }

            e.Graphics.SmoothingMode = old;
        }
    }

    private sealed class Colors : ProfessionalColorTable
    {
        private readonly Theme _theme;

        public Colors(Theme theme)
        {
            _theme = theme;
            UseSystemColors = false;
        }

        public override Color ToolStripDropDownBackground => _theme.Card;
        public override Color MenuBorder => _theme.Border;
        public override Color MenuItemBorder => _theme.Hover;
        public override Color MenuItemSelected => _theme.Hover;
        public override Color MenuItemSelectedGradientBegin => _theme.Hover;
        public override Color MenuItemSelectedGradientEnd => _theme.Hover;
        public override Color MenuItemPressedGradientBegin => _theme.Hover;
        public override Color MenuItemPressedGradientEnd => _theme.Hover;
        public override Color ImageMarginGradientBegin => _theme.Card;
        public override Color ImageMarginGradientMiddle => _theme.Card;
        public override Color ImageMarginGradientEnd => _theme.Card;
        public override Color SeparatorDark => _theme.Border;
        public override Color SeparatorLight => _theme.Card;
    }
}
