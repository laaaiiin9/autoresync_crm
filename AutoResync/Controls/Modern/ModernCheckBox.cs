using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    /// <summary>
    /// Flat rounded CheckBox with Teal active fill and high-contrast checkmark.
    /// </summary>
    public class ModernCheckBox : CheckBox, IThemeable
    {
        public ModernCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            Font = Theme.BodyFont;
            ForeColor = Theme.TextPrimary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent != null ? Parent.BackColor : Theme.CanvasBackground;
            using (var clear = new SolidBrush(bg))
                g.FillRectangle(clear, ClientRectangle);

            int boxSize = 18;
            int y = (Height - boxSize) / 2;
            Rectangle boxRect = new Rectangle(1, y, boxSize, boxSize);

            using (GraphicsPath path = Theme.CreateRoundedRectPath(boxRect, 4))
            {
                Color fill = Checked ? Theme.PrimaryButtonBg : Theme.InputBackground;
                Color border = Checked ? Theme.PrimaryButtonBg : (Focused ? Theme.Teal : Theme.Border);

                using (var fillBrush = new SolidBrush(fill))
                    g.FillPath(fillBrush, path);
                using (var pen = new Pen(border, 1.5f))
                    g.DrawPath(pen, path);

                if (Checked)
                {
                    using (var checkPen = new Pen(Theme.PrimaryButtonText, 2f))
                    {
                        checkPen.StartCap = LineCap.Round;
                        checkPen.EndCap = LineCap.Round;
                        g.DrawLines(checkPen, new[]
                        {
                            new Point(boxRect.X + 4, boxRect.Y + 9),
                            new Point(boxRect.X + 8, boxRect.Y + 13),
                            new Point(boxRect.X + 14, boxRect.Y + 5)
                        });
                    }
                }
            }

            Rectangle textRect = new Rectangle(boxSize + 8, 0, Math.Max(0, Width - boxSize - 8), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? Theme.TextPrimary : Theme.TextDisabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
