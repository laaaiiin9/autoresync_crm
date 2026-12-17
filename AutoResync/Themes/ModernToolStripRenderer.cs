using System.Drawing;
using System.Windows.Forms;

namespace AutoResync.Themes
{
    /// <summary>
    /// Flat, modern ToolStrip / MenuStrip / StatusStrip renderer harmonized with Theme tokens.
    /// Compatible with both .NET Framework 4.8 and .NET 10.
    /// </summary>
    public sealed class ModernToolStripRenderer : ToolStripProfessionalRenderer
    {
        public ModernToolStripRenderer() : base(new ModernColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Theme.Border))
            {
                e.Graphics.DrawLine(pen, 0, e.AffectedBounds.Height - 1, e.AffectedBounds.Width, e.AffectedBounds.Height - 1);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
                e.TextColor = Color.White;
            else
                e.TextColor = Theme.TextPrimary;
            base.OnRenderItemText(e);
        }

        private sealed class ModernColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Theme.Surface;
            public override Color ImageMarginGradientBegin => Theme.Surface;
            public override Color ImageMarginGradientMiddle => Theme.Surface;
            public override Color ImageMarginGradientEnd => Theme.Surface;
            public override Color MenuBorder => Theme.Border;
            public override Color MenuItemBorder => Theme.Teal;
            public override Color MenuItemSelected => Theme.SlateBlue;
            public override Color MenuStripGradientBegin => Theme.Surface;
            public override Color MenuStripGradientEnd => Theme.Surface;
            public override Color MenuItemSelectedGradientBegin => Theme.SlateBlue;
            public override Color MenuItemSelectedGradientEnd => Theme.SlateBlue;
            public override Color MenuItemPressedGradientBegin => Theme.Navy;
            public override Color MenuItemPressedGradientEnd => Theme.Navy;
            public override Color ToolStripGradientBegin => Theme.Surface;
            public override Color ToolStripGradientMiddle => Theme.Surface;
            public override Color ToolStripGradientEnd => Theme.Surface;
            public override Color StatusStripGradientBegin => Theme.Navy;
            public override Color StatusStripGradientEnd => Theme.Navy;
            public override Color SeparatorDark => Theme.Border;
            public override Color SeparatorLight => Theme.Border;
            public override Color ButtonSelectedHighlight => Theme.SlateBlue;
            public override Color ButtonSelectedBorder => Theme.Teal;
            public override Color ButtonPressedHighlight => Theme.Navy;
            public override Color ButtonPressedBorder => Theme.Teal;
        }
    }
}
