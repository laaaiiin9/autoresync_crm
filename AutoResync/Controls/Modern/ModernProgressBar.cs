using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Modern
{
    /// <summary>
    /// Smooth rounded ProgressBar harmonized with Mint track and Teal fill.
    /// </summary>
    public class ModernProgressBar : ProgressBar, IThemeable
    {
        public ModernProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 10;
        }

        public void ApplyTheme()
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent != null ? Parent.BackColor : Theme.CanvasBackground;
            using (var clear = new SolidBrush(bg))
                g.FillRectangle(clear, ClientRectangle);

            int radius = Math.Max(2, Height / 2);
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath trackPath = Theme.CreateRoundedRectPath(track, radius))
            using (var trackBrush = new SolidBrush(Theme.SurfaceAlt))
                g.FillPath(trackBrush, trackPath);

            double ratio = Maximum > Minimum ? (double)(Value - Minimum) / (Maximum - Minimum) : 0;
            int fillWidth = (int)Math.Round(track.Width * Math.Max(0, Math.Min(1, ratio)));
            if (fillWidth > 2)
            {
                Rectangle fillRect = new Rectangle(0, 0, fillWidth, Height - 1);
                using (GraphicsPath fillPath = Theme.CreateRoundedRectPath(fillRect, radius))
                using (var fillBrush = new SolidBrush(Theme.Teal))
                    g.FillPath(fillBrush, fillPath);
            }
        }
    }
}
