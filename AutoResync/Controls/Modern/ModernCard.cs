using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    /// <summary>
    /// Double-buffered rounded Card container with subtle border, soft shadow, and optional accent bar.
    /// </summary>
    public class ModernCard : Panel, IThemeable
    {
        private int _cornerRadius = Theme.RadiusMD;
        private Color _accentColor = Color.Transparent;
        private bool _showShadow = true;

        public ModernCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Padding = new Padding(Theme.SpaceMD);
            ApplyTheme();
        }

        [Category("AutoResync")]
        [DefaultValue(Theme.RadiusMD)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        [Category("AutoResync")]
        public Color AccentColor
        {
            get { return _accentColor; }
            set { _accentColor = value; Invalidate(); }
        }

        [Category("AutoResync")]
        [DefaultValue(true)]
        public bool ShowShadow
        {
            get { return _showShadow; }
            set { _showShadow = value; Invalidate(); }
        }

        public void ApplyTheme()
        {
            BackColor = Theme.Surface;
            ForeColor = Theme.TextPrimary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.CanvasBackground;
            using (var clear = new SolidBrush(parentBg))
                g.FillRectangle(clear, ClientRectangle);

            int shadowOffset = _showShadow ? 2 : 0;
            Rectangle cardRect = new Rectangle(1, 1, Width - 3 - shadowOffset, Height - 3 - shadowOffset);
            if (cardRect.Width <= 4 || cardRect.Height <= 4) return;

            if (_showShadow)
            {
                Rectangle shadowRect = new Rectangle(cardRect.X + 1, cardRect.Y + 2, cardRect.Width, cardRect.Height);
                Color shadowColor = Theme.IsDark ? Color.FromArgb(45, 0, 0, 0) : Color.FromArgb(18, 20, 27, 43);
                using (GraphicsPath shadowPath = Theme.CreateRoundedRectPath(shadowRect, _cornerRadius))
                using (var shadowBrush = new SolidBrush(shadowColor))
                    g.FillPath(shadowBrush, shadowPath);
            }

            using (GraphicsPath path = Theme.CreateRoundedRectPath(cardRect, _cornerRadius))
            {
                using (var fill = new SolidBrush(BackColor))
                    g.FillPath(fill, path);

                if (_accentColor != Color.Transparent)
                {
                    g.SetClip(path);
                    using (var accentBrush = new SolidBrush(_accentColor))
                        g.FillRectangle(accentBrush, cardRect.X, cardRect.Y, 4, cardRect.Height);
                    g.ResetClip();
                }

                using (var pen = new Pen(Theme.Border, 1f))
                    g.DrawPath(pen, path);
            }
        }
    }
}
