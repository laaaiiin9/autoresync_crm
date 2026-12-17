using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoResync.Themes
{
    /// <summary>
    /// Wraps any WinForms TabControl at runtime in a clean, pure-managed rounded-card Underline Tabs container
    /// (vector icon + label + active teal underline + flat divider) while hiding the legacy 3D Win32 tab chrome.
    /// Keeps 100% Visual Studio Designer compatibility with zero .Designer.cs edits and zero Win32 paint hacks.
    /// </summary>
    internal static class ModernTabPainter
    {
        public static void Attach(TabControl tab)
        {
            if (tab == null || tab.Parent == null) return;
            if (tab.Parent.Parent is ModernTabCard) return;

            Control originalParent = tab.Parent;
            int zIndex = originalParent.Controls.GetChildIndex(tab);

            var card = new ModernTabCard(tab)
            {
                Name = (tab.Name ?? "tab") + "_ModernCard",
                Dock = tab.Dock,
                Location = tab.Location,
                Size = tab.Size,
                MinimumSize = tab.MinimumSize,
                Margin = tab.Margin,
                Anchor = tab.Anchor,
                Visible = tab.Visible
            };

            originalParent.SuspendLayout();
            try
            {
                originalParent.Controls.Remove(tab);
                card.HostTabControl(tab);
                originalParent.Controls.Add(card);
                originalParent.Controls.SetChildIndex(card, zIndex);
            }
            finally
            {
                originalParent.ResumeLayout(true);
            }
        }

        private sealed class ModernTabCard : Panel
        {
            private readonly TabControl _tab;
            private readonly ModernTabHeaderBar _headerBar;
            private readonly Panel _clipHost;

            public ModernTabCard(TabControl tab)
            {
                _tab = tab;
                DoubleBuffered = true;
                BackColor = Theme.Surface;
                Padding = new Padding(1, 1, 1, 1);

                _headerBar = new ModernTabHeaderBar(tab)
                {
                    Dock = DockStyle.Top,
                    Height = 48
                };

                _clipHost = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Theme.Surface,
                    Padding = new Padding(0),
                    Margin = new Padding(0)
                };
                ThemeManager.EnableDoubleBuffering(_clipHost);
                _clipHost.Resize += (s, e) => PositionInnerTab();
                _clipHost.Layout += (s, e) => PositionInnerTab();

                Controls.Add(_clipHost);
                Controls.Add(_headerBar);
            }

            public void HostTabControl(TabControl tab)
            {
                tab.Dock = DockStyle.None;
                tab.Anchor = AnchorStyles.None;
                tab.Appearance = TabAppearance.FlatButtons;
                tab.SizeMode = TabSizeMode.Fixed;
                tab.ItemSize = new Size(0, 1);
                tab.Multiline = false;

                foreach (TabPage tp in tab.TabPages)
                {
                    tp.BackColor = Theme.Surface;
                    tp.ForeColor = Theme.TextPrimary;
                    tp.UseVisualStyleBackColor = false;
                }

                _clipHost.Controls.Add(tab);
                PositionInnerTab();
                _headerBar.SyncTabs();
            }

            private void PositionInnerTab()
            {
                if (_tab == null || _tab.IsDisposed || _clipHost == null) return;
                // Clip away the 4px native SysTabControl32 border and 1px hidden tab strip cleanly
                _tab.Bounds = new Rectangle(-4, -5, _clipHost.ClientSize.Width + 8, _clipHost.ClientSize.Height + 9);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var borderPen = new Pen(Color.FromArgb(214, 228, 224), 1f))
                {
                    e.Graphics.DrawRectangle(borderPen, rect);
                }
            }
        }

        private sealed class ModernTabHeaderBar : Control
        {
            private readonly TabControl _tab;
            private readonly List<Rectangle> _tabRects = new List<Rectangle>();
            private int _hoveredIndex = -1;

            public ModernTabHeaderBar(TabControl tab)
            {
                _tab = tab;
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.UserPaint,
                    true);
                BackColor = Theme.Surface;
                Font = Theme.BodyFont;

                _tab.SelectedIndexChanged += (s, e) => Invalidate();
                _tab.ControlAdded += (s, e) => SyncTabs();
                _tab.ControlRemoved += (s, e) => SyncTabs();
            }

            public void SyncTabs()
            {
                if (IsDisposed || _tab == null || _tab.IsDisposed) return;
                foreach (TabPage tp in _tab.TabPages)
                {
                    tp.BackColor = Theme.Surface;
                    tp.ForeColor = Theme.TextPrimary;
                    tp.UseVisualStyleBackColor = false;
                }
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int hit = -1;
                for (int i = 0; i < _tabRects.Count; i++)
                {
                    if (_tabRects[i].Contains(e.Location))
                    {
                        hit = i;
                        break;
                    }
                }
                if (hit != _hoveredIndex)
                {
                    _hoveredIndex = hit;
                    Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoveredIndex != -1)
                {
                    _hoveredIndex = -1;
                    Cursor = Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (e.Button != MouseButtons.Left || _tab == null || _tab.IsDisposed) return;
                for (int i = 0; i < _tabRects.Count && i < _tab.TabCount; i++)
                {
                    if (_tabRects[i].Contains(e.Location))
                    {
                        if (_tab.SelectedIndex != i)
                        {
                            _tab.SelectedIndex = i;
                        }
                        Invalidate();
                        break;
                    }
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (var bg = new SolidBrush(Theme.Surface))
                    g.FillRectangle(bg, ClientRectangle);

                // Subtle full-width divider along the bottom edge of the tab header strip
                using (var divider = new Pen(Color.FromArgb(224, 234, 231), 1f))
                    g.DrawLine(divider, 0, Height - 1, Width, Height - 1);

                _tabRects.Clear();
                if (_tab == null || _tab.IsDisposed || _tab.TabCount == 0) return;

                Color activeAccent = Color.FromArgb(15, 95, 118); // Deep Teal-Slate
                Color inactiveText = Color.FromArgb(71, 85, 105); // Slate 600
                Color inactiveIcon = Color.FromArgb(100, 116, 139); // Slate 500
                Color hoverText = Theme.Navy;
                Color hoverBg = Color.FromArgb(241, 248, 246);

                const int iconSize = 15;
                const int iconGap = 8;
                const int padX = 18;
                int x = 12;

                for (int i = 0; i < _tab.TabCount; i++)
                {
                    string title = _tab.TabPages[i].Text ?? string.Empty;
                    bool isSelected = (i == _tab.SelectedIndex);
                    bool isHovered = (!isSelected && i == _hoveredIndex);

                    Font measureFont = Theme.BodyBoldFont;
                    Size textSize = TextRenderer.MeasureText(g, title, measureFont, new Size(int.MaxValue, Height), TextFormatFlags.NoPadding);
                    int tabWidth = padX + iconSize + iconGap + textSize.Width + padX;
                    Rectangle tabRect = new Rectangle(x, 0, tabWidth, Height);
                    _tabRects.Add(tabRect);

                    if (isHovered)
                    {
                        Rectangle pill = new Rectangle(tabRect.Left + 4, 7, Math.Max(10, tabRect.Width - 8), Math.Max(16, Height - 15));
                        using (GraphicsPath hp = Theme.CreateRoundedRectPath(pill, 6))
                        using (var hb = new SolidBrush(hoverBg))
                            g.FillPath(hb, hp);
                    }

                    Color fg = isSelected ? activeAccent : (isHovered ? hoverText : inactiveText);
                    Color iconColor = isSelected ? activeAccent : (isHovered ? Theme.SlateBlue : inactiveIcon);
                    Font drawFont = isSelected ? Theme.BodyBoldFont : Theme.BodyFont;

                    int iconX = tabRect.Left + padX;
                    int iconY = (Height - iconSize) / 2;
                    DrawTabIcon(g, title, new Rectangle(iconX, iconY, iconSize, iconSize), iconColor);

                    Rectangle textRect = new Rectangle(iconX + iconSize + iconGap, 0, textSize.Width + 6, Height);
                    TextRenderer.DrawText(
                        g,
                        title,
                        drawFont,
                        textRect,
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                    if (isSelected)
                    {
                        using (var underline = new SolidBrush(activeAccent))
                            g.FillRectangle(underline, tabRect.Left + 4, Height - 3, Math.Max(16, tabRect.Width - 8), 3);
                    }

                    x += tabWidth + 4;
                }
            }

            private static void DrawTabIcon(Graphics g, string tabTitle, Rectangle bounds, Color color)
            {
                string lower = (tabTitle ?? string.Empty).ToLowerInvariant();
                using (var pen = new Pen(color, 1.45f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (lower.Contains("loyalty"))
                    {
                        DrawStarIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("customer"))
                    {
                        DrawUsersIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("discount") || lower.Contains("promo"))
                    {
                        DrawPercentIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("request"))
                    {
                        DrawClipboardIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("performance") || lower.Contains("mechanic") || lower.Contains("metric"))
                    {
                        DrawBarChartIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("repair") || lower.Contains("job"))
                    {
                        DrawWrenchIcon(g, pen, bounds);
                    }
                    else if (lower.Contains("equipment") || lower.Contains("inventory") || lower.Contains("tool"))
                    {
                        DrawBoxIcon(g, pen, bounds);
                    }
                    else
                    {
                        g.DrawRectangle(pen, bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4);
                        g.DrawLine(pen, bounds.X + 5, bounds.Y + 6, bounds.Right - 5, bounds.Y + 6);
                        g.DrawLine(pen, bounds.X + 5, bounds.Y + 10, bounds.Right - 6, bounds.Y + 10);
                    }
                }
            }

            private static void DrawStarIcon(Graphics g, Pen pen, Rectangle b)
            {
                float cx = b.X + b.Width / 2f;
                float cy = b.Y + b.Height / 2f + 0.5f;
                float outerR = b.Width * 0.48f;
                float innerR = outerR * 0.44f;
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double angle = -Math.PI / 2.0 + i * Math.PI / 5.0;
                    float r = (i % 2 == 0) ? outerR : innerR;
                    pts[i] = new PointF(cx + (float)(Math.Cos(angle) * r), cy + (float)(Math.Sin(angle) * r));
                }
                g.DrawPolygon(pen, pts);
            }

            private static void DrawUsersIcon(Graphics g, Pen pen, Rectangle b)
            {
                g.DrawEllipse(pen, b.X + 3, b.Y + 2, 5, 5);
                g.DrawArc(pen, b.X + 1, b.Y + 9, 9, 8, 180, 180);
                g.DrawArc(pen, b.X + 8.5f, b.Y + 2.8f, 4, 4, -80, 160);
                g.DrawArc(pen, b.X + 8.5f, b.Y + 9.5f, 6, 7, 250, 110);
            }

            private static void DrawPercentIcon(Graphics g, Pen pen, Rectangle b)
            {
                g.DrawLine(pen, b.X + 3, b.Bottom - 3, b.Right - 3, b.Y + 3);
                g.DrawEllipse(pen, b.X + 2.5f, b.Y + 2.5f, 3.5f, 3.5f);
                g.DrawEllipse(pen, b.Right - 6f, b.Bottom - 6f, 3.5f, 3.5f);
            }

            private static void DrawClipboardIcon(Graphics g, Pen pen, Rectangle b)
            {
                g.DrawRectangle(pen, b.X + 2.5f, b.Y + 3.5f, b.Width - 5f, b.Height - 5f);
                g.DrawRectangle(pen, b.X + 5f, b.Y + 1.5f, b.Width - 10f, 3f);
                g.DrawLine(pen, b.X + 5f, b.Y + 8.5f, b.Right - 5f, b.Y + 8.5f);
                g.DrawLine(pen, b.X + 5f, b.Y + 11.5f, b.Right - 6.5f, b.Y + 11.5f);
            }

            private static void DrawBarChartIcon(Graphics g, Pen pen, Rectangle b)
            {
                g.DrawLine(pen, b.X + 2, b.Bottom - 2, b.Right - 2, b.Bottom - 2);
                g.DrawRectangle(pen, b.X + 3, b.Y + 8, 2.5f, b.Height - 10);
                g.DrawRectangle(pen, b.X + 6.8f, b.Y + 4, 2.5f, b.Height - 6);
                g.DrawRectangle(pen, b.X + 10.6f, b.Y + 6, 2.5f, b.Height - 8);
            }

            private static void DrawWrenchIcon(Graphics g, Pen pen, Rectangle b)
            {
                g.DrawLine(pen, b.X + 3, b.Bottom - 3, b.Right - 5, b.Y + 5);
                g.DrawArc(pen, b.Right - 7.5f, b.Y + 1.5f, 6f, 6f, 45, 270);
            }

            private static void DrawBoxIcon(Graphics g, Pen pen, Rectangle b)
            {
                float cx = b.X + b.Width / 2f;
                g.DrawPolygon(pen, new[]
                {
                    new PointF(cx, b.Y + 1.5f),
                    new PointF(b.Right - 1.5f, b.Y + 5f),
                    new PointF(b.Right - 1.5f, b.Bottom - 4.5f),
                    new PointF(cx, b.Bottom - 1.5f),
                    new PointF(b.X + 1.5f, b.Bottom - 4.5f),
                    new PointF(b.X + 1.5f, b.Y + 5f)
                });
                g.DrawLine(pen, b.X + 1.5f, b.Y + 5f, cx, b.Y + 8.5f);
                g.DrawLine(pen, b.Right - 1.5f, b.Y + 5f, cx, b.Y + 8.5f);
                g.DrawLine(pen, cx, b.Y + 8.5f, cx, b.Bottom - 1.5f);
            }
        }
    }
}
