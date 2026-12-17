using System.Drawing;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    /// <summary>
    /// Flat, owner-drawn TabControl with Teal active underline and zero legacy 3D borders.
    /// </summary>
    public class ModernTabControl : TabControl, IThemeable
    {
        public ModernTabControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DrawMode = TabDrawMode.OwnerDrawFixed;
            SizeMode = TabSizeMode.Fixed;
            ItemSize = new Size(160, 36);
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            Font = Theme.BodyFont;
            foreach (TabPage tp in TabPages)
            {
                tp.BackColor = Theme.CanvasBackground;
                tp.ForeColor = Theme.TextPrimary;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var bg = new SolidBrush(Theme.CanvasBackground))
                g.FillRectangle(bg, ClientRectangle);

            // Bottom divider under tab strip
            int headerBottom = ItemSize.Height + 2;
            using (var borderPen = new Pen(Theme.Border, 1f))
                g.DrawLine(borderPen, 0, headerBottom, Width, headerBottom);

            for (int i = 0; i < TabCount; i++)
            {
                Rectangle tabRect = GetTabRect(i);
                bool selected = (i == SelectedIndex);

                Color fill = selected ? Theme.Surface : Theme.CanvasBackground;
                Color text = selected ? Theme.TextPrimary : Theme.TextSecondary;

                using (var fillBrush = new SolidBrush(fill))
                    g.FillRectangle(fillBrush, tabRect);

                if (selected)
                {
                    using (var accentBrush = new SolidBrush(Theme.Teal))
                        g.FillRectangle(accentBrush, tabRect.X, tabRect.Bottom - 3, tabRect.Width, 3);
                }

                Font f = selected ? Theme.BodyBoldFont : Theme.BodyFont;
                TextRenderer.DrawText(g, TabPages[i].Text, f, tabRect, text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
