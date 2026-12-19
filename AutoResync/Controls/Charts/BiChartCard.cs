using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AutoResync.DTOs.Tenant;
using AutoResync.Themes;

namespace AutoResync.Controls.Charts
{
    /// <summary>
    /// Modern, flicker-free, anti-aliased GDI+ chart card supporting 6 clean SaaS chart styles:
    /// Column, Pie, Line, Horizontal Bar, Area, and Column-Line Combo, aligned with the
    /// AutoResync Navy / Slate Blue / Teal / Mint palette and smooth interactive hover tooltips.
    /// </summary>
    public sealed class BiChartCard : Panel, IThemeable
    {
        private readonly Panel _header;
        private readonly Label _lblTitle;
        private readonly Label _lblSubtitle;
        private readonly ToolTip _subtitleTooltip;
        private readonly CanvasPanel _canvas;
        private readonly Label _lblEmpty;

        private BiChartResponseDto _data;
        private SeriesChartType _chartType = SeriesChartType.Column;
        private bool _isColumnLineCombo;
        private int _hoveredIndex = -1;
        private Point _mousePos = Point.Empty;

        private Action _onChartClicked;
        private Action<ChartPointDto, int> _onDataPointClicked;

        private readonly List<HitRegion> _hitRegions = new List<HitRegion>();

        private sealed class HitRegion
        {
            public int Index { get; set; }
            public RectangleF Bounds { get; set; }
            public PointF Anchor { get; set; }
            public float StartAngle { get; set; }
            public float SweepAngle { get; set; }
            public PointF PieCenter { get; set; }
            public float PieRadius { get; set; }
            public bool IsPie { get; set; }
        }

        private sealed class CanvasPanel : Panel
        {
            public CanvasPanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }
        }

        public BiChartCard()
        {
            DoubleBuffered = true;
            BackColor = Theme.Surface;
            Padding = new Padding(18, 14, 18, 14);
            Margin = new Padding(0, 0, 14, 14);
            Size = new Size(460, 325);

            Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, Width - 1, Height - 1);
                using (var path = Theme.CreateRoundedRectPath(rect, Theme.RadiusMD))
                {
                    using (var fill = new SolidBrush(Theme.Surface))
                        e.Graphics.FillPath(fill, path);
                    e.Graphics.SetClip(path);
                    using (var accent = new SolidBrush(Theme.Teal))
                        e.Graphics.FillRectangle(accent, 0, 0, Width, 3);
                    e.Graphics.ResetClip();
                    using (var pen = new Pen(Theme.Border, 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            _header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Theme.Surface
            };

            _lblTitle = new Label
            {
                Text = "Chart",
                Font = Theme.SectionFont,
                ForeColor = Theme.TextPrimary,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            _lblSubtitle = new Label
            {
                Text = string.Empty,
                Font = Theme.CaptionFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(0, 22),
                Size = new Size(424, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _subtitleTooltip = new ToolTip();

            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);

            _canvas = new CanvasPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Surface
            };
            _canvas.Paint += Canvas_Paint;
            _canvas.MouseMove += Canvas_MouseMove;
            _canvas.MouseClick += Canvas_MouseClick;
            _canvas.MouseLeave += (s, e) =>
            {
                if (_hoveredIndex != -1)
                {
                    _hoveredIndex = -1;
                    _canvas.Invalidate();
                }
            };

            _lblEmpty = new Label
            {
                Text = "No recorded data for the selected filters.",
                ForeColor = Theme.TextSecondary,
                Font = Theme.BodyFont,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };

            Controls.Add(_canvas);
            Controls.Add(_lblEmpty);
            Controls.Add(_header);

            MouseClick += CardHeaderOrBody_MouseClick;
            _header.MouseClick += CardHeaderOrBody_MouseClick;
            _lblTitle.MouseClick += CardHeaderOrBody_MouseClick;
            _lblSubtitle.MouseClick += CardHeaderOrBody_MouseClick;
            _lblEmpty.MouseClick += CardHeaderOrBody_MouseClick;
        }

        public void AttachInteractiveClick(Action onChartClicked, Action<ChartPointDto, int> onDataPointClicked = null)
        {
            _onChartClicked = onChartClicked;
            _onDataPointClicked = onDataPointClicked;
            bool clickable = onChartClicked != null || onDataPointClicked != null;
            System.Windows.Forms.Cursor hand = clickable ? Cursors.Hand : Cursors.Default;
            this.Cursor = hand;
            _header.Cursor = hand;
            _lblTitle.Cursor = hand;
            _lblSubtitle.Cursor = hand;
            _canvas.Cursor = hand;
            _lblEmpty.Cursor = hand;
        }

        private void CardHeaderOrBody_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _onChartClicked?.Invoke();
        }

        private void Canvas_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int hitIdx = HitTestPoint(e.Location);
            if (hitIdx >= 0 && _data != null && _data.Points != null && hitIdx < _data.Points.Count && _onDataPointClicked != null)
            {
                _onDataPointClicked.Invoke(_data.Points[hitIdx], hitIdx);
                return;
            }
            _onChartClicked?.Invoke();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.Surface;
            _header.BackColor = Theme.Surface;
            _canvas.BackColor = Theme.Surface;
            _lblTitle.ForeColor = Theme.TextPrimary;
            _lblSubtitle.ForeColor = Theme.TextSecondary;
            _lblEmpty.ForeColor = Theme.TextSecondary;
            Invalidate(true);
        }

        public void RenderChart(BiChartResponseDto data, SeriesChartType chartType, bool isColumnLineCombo = false)
        {
            _data = data;
            _chartType = chartType;
            _isColumnLineCombo = isColumnLineCombo;
            _hoveredIndex = -1;

            string title = data != null && !string.IsNullOrWhiteSpace(data.Title) ? data.Title : "Chart";
            string subtitle = data != null && !string.IsNullOrWhiteSpace(data.Subtitle)
                ? data.Subtitle
                : ("Visual breakdown of " + title.ToLowerInvariant() + ".");
            _lblTitle.Text = title;
            _lblSubtitle.Text = subtitle;
            _subtitleTooltip.SetToolTip(_lblSubtitle, subtitle);

            bool hasPoints = data != null && data.Points != null && data.Points.Count > 0;
            _canvas.Visible = hasPoints;
            _lblEmpty.Visible = !hasPoints;
            _canvas.Invalidate();
        }

        private int HitTestPoint(Point location)
        {
            for (int i = 0; i < _hitRegions.Count; i++)
            {
                HitRegion hr = _hitRegions[i];
                if (hr.IsPie)
                {
                    float dx = location.X - hr.PieCenter.X;
                    float dy = location.Y - hr.PieCenter.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist <= hr.PieRadius)
                    {
                        float angle = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                        if (angle < 0) angle += 360f;
                        float rel = (angle - hr.StartAngle + 360f) % 360f;
                        if (rel <= hr.SweepAngle)
                        {
                            return hr.Index;
                        }
                    }
                }
                else if (hr.Bounds.Contains(location))
                {
                    return hr.Index;
                }
            }
            return -1;
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            _mousePos = e.Location;
            int found = HitTestPoint(e.Location);

            if (found != _hoveredIndex)
            {
                _hoveredIndex = found;
                _canvas.Invalidate();
            }
        }

        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            _hitRegions.Clear();
            if (_data == null || _data.Points == null || _data.Points.Count == 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle bounds = _canvas.ClientRectangle;
            if (bounds.Width < 80 || bounds.Height < 80) return;

            List<ChartPointDto> points = _data.Points;
            bool hasSecondary = !string.IsNullOrWhiteSpace(_data.SecondarySeriesName) &&
                                points.Any(p => p.SecondaryValue != 0m);

            if (!_isColumnLineCombo && (_chartType == SeriesChartType.Pie || _chartType == SeriesChartType.Doughnut))
            {
                DrawPieChart(g, bounds, points, isDoughnut: _chartType == SeriesChartType.Doughnut);
            }
            else if (!_isColumnLineCombo && _chartType == SeriesChartType.Bar)
            {
                DrawHorizontalBarChart(g, bounds, points);
            }
            else if (!_isColumnLineCombo && _chartType == SeriesChartType.Line)
            {
                DrawLineOrAreaChart(g, bounds, points, hasSecondary, fillArea: false);
            }
            else if (!_isColumnLineCombo && (_chartType == SeriesChartType.Area || _chartType == SeriesChartType.SplineArea))
            {
                DrawLineOrAreaChart(g, bounds, points, hasSecondary, fillArea: true);
            }
            else
            {
                DrawColumnChart(g, bounds, points, hasSecondary, _isColumnLineCombo);
            }

            if (_hoveredIndex >= 0 && _hoveredIndex < points.Count)
            {
                DrawHoverTooltip(g, bounds, points[_hoveredIndex], hasSecondary);
            }
        }

        private void DrawColumnChart(Graphics g, Rectangle bounds, List<ChartPointDto> points, bool hasSecondary, bool comboLine)
        {
            int topPad = (hasSecondary || comboLine) ? 26 : 14;
            int bottomPad = 42;
            int leftPad = 54;
            int rightPad = 16;

            RectangleF plot = new RectangleF(leftPad, topPad, bounds.Width - leftPad - rightPad, bounds.Height - topPad - bottomPad);
            if (plot.Width < 30 || plot.Height < 30) return;

            if (comboLine)
            {
                DrawCompactLegend(g, bounds, new[]
                {
                    Tuple.Create(_data.PrimarySeriesName ?? "Value", Theme.TealDeep, false),
                    Tuple.Create(hasSecondary ? _data.SecondarySeriesName : "Trend", Theme.Navy, true)
                });
            }
            else if (hasSecondary)
            {
                DrawCompactLegend(g, bounds, new[]
                {
                    Tuple.Create(_data.PrimarySeriesName ?? "Primary", Theme.TealDeep, false),
                    Tuple.Create(_data.SecondarySeriesName, ColorTranslator.FromHtml("#2E8B7A"), false)
                });
            }

            double maxVal = ComputeNiceMax(points.Select(p => Math.Max((double)p.Value, hasSecondary ? (double)p.SecondaryValue : 0d)));
            DrawAxesAndHorizontalGrid(g, plot, maxVal);

            int n = points.Count;
            float slotW = plot.Width / n;
            Color[] palette = Theme.ChartPalette;
            int labelStep = n > 10 ? (int)Math.Ceiling(n / 6.0) : 1;

            var trendPts = new List<PointF>();
            double running = 0d;

            for (int i = 0; i < n; i++)
            {
                ChartPointDto pt = points[i];
                float cx = plot.Left + (i * slotW) + (slotW / 2f);
                bool hovered = i == _hoveredIndex;

                if (hasSecondary && !comboLine)
                {
                    float barW = Math.Max(6f, Math.Min(26f, slotW * 0.34f));
                    float h1 = (float)(plot.Height * ((double)pt.Value / maxVal));
                    float h2 = (float)(plot.Height * ((double)pt.SecondaryValue / maxVal));
                    RectangleF r1 = new RectangleF(cx - barW - 2f, plot.Bottom - h1, barW, Math.Max(2f, h1));
                    RectangleF r2 = new RectangleF(cx + 2f, plot.Bottom - h2, barW, Math.Max(2f, h2));

                    FillTopRoundedRect(g, r1, hovered ? Theme.SlateBlue : Theme.TealDeep, 5f);
                    FillTopRoundedRect(g, r2, hovered ? Theme.Teal : ColorTranslator.FromHtml("#2E8B7A"), 5f);
                }
                else
                {
                    float barW = Math.Max(10f, Math.Min(42f, slotW * 0.56f));
                    float h = (float)(plot.Height * ((double)pt.Value / maxVal));
                    RectangleF r = new RectangleF(cx - (barW / 2f), plot.Bottom - h, barW, Math.Max(2f, h));
                    Color barColor = comboLine ? Theme.Teal : palette[i % palette.Length];
                    if (hovered) barColor = ControlPaint.Dark(barColor, 0.08f);

                    FillTopRoundedRect(g, r, barColor, 6f);

                    if (n <= 8 && !comboLine)
                    {
                        string valText = FormatCompact((double)pt.Value);
                        SizeF sz = g.MeasureString(valText, Theme.CaptionBoldFont);
                        using (var br = new SolidBrush(Theme.Navy))
                            g.DrawString(valText, Theme.CaptionBoldFont, br, cx - sz.Width / 2f, Math.Max(plot.Top - 14, r.Top - sz.Height - 2));
                    }
                }

                if (comboLine)
                {
                    double lineVal;
                    if (hasSecondary) lineVal = (double)pt.SecondaryValue;
                    else { running += (double)pt.Value; lineVal = running / (i + 1); }
                    float ly = plot.Bottom - (float)(plot.Height * (lineVal / maxVal));
                    trendPts.Add(new PointF(cx, ly));
                }

                _hitRegions.Add(new HitRegion
                {
                    Index = i,
                    Bounds = new RectangleF(plot.Left + i * slotW, plot.Top, slotW, plot.Height),
                    Anchor = new PointF(cx, plot.Bottom - (float)(plot.Height * ((double)pt.Value / maxVal)))
                });

                if (i % labelStep == 0 || i == n - 1)
                {
                    DrawXLabel(g, pt.Label, cx, plot.Bottom + 6, slotW * labelStep);
                }
            }

            if (comboLine && trendPts.Count >= 2)
            {
                using (var dashPen = new Pen(Theme.Navy, 2.5f) { DashStyle = DashStyle.Dash })
                {
                    g.DrawLines(dashPen, trendPts.ToArray());
                }
                foreach (PointF p in trendPts)
                {
                    DrawMarker(g, p, Theme.Navy, 4.5f);
                }
            }
        }

        private void DrawLineOrAreaChart(Graphics g, Rectangle bounds, List<ChartPointDto> points, bool hasSecondary, bool fillArea)
        {
            int topPad = 26;
            int bottomPad = 42;
            int leftPad = 54;
            int rightPad = 20;

            RectangleF plot = new RectangleF(leftPad, topPad, bounds.Width - leftPad - rightPad, bounds.Height - topPad - bottomPad);
            if (plot.Width < 30 || plot.Height < 30) return;

            var legendItems = new List<Tuple<string, Color, bool>>
            {
                Tuple.Create(_data.PrimarySeriesName ?? "Value", Theme.TealDeep, false)
            };
            if (hasSecondary)
            {
                legendItems.Add(Tuple.Create(_data.SecondarySeriesName, ColorTranslator.FromHtml("#2E8B7A"), false));
            }
            DrawCompactLegend(g, bounds, legendItems);

            double maxVal = ComputeNiceMax(points.Select(p => Math.Max((double)p.Value, hasSecondary ? (double)p.SecondaryValue : 0d)));
            DrawAxesAndHorizontalGrid(g, plot, maxVal);

            int n = points.Count;
            float stepX = n > 1 ? plot.Width / (n - 1) : plot.Width;
            int labelStep = n > 10 ? (int)Math.Ceiling(n / 6.0) : 1;

            var p1 = new List<PointF>();
            var p2 = new List<PointF>();

            for (int i = 0; i < n; i++)
            {
                ChartPointDto pt = points[i];
                float x = n > 1 ? plot.Left + (i * stepX) : plot.Left + (plot.Width / 2f);
                float y1 = plot.Bottom - (float)(plot.Height * ((double)pt.Value / maxVal));
                p1.Add(new PointF(x, y1));

                if (hasSecondary)
                {
                    float y2 = plot.Bottom - (float)(plot.Height * ((double)pt.SecondaryValue / maxVal));
                    p2.Add(new PointF(x, y2));
                }

                float hitW = Math.Max(18f, n > 1 ? stepX : plot.Width);
                _hitRegions.Add(new HitRegion
                {
                    Index = i,
                    Bounds = new RectangleF(x - hitW / 2f, plot.Top, hitW, plot.Height),
                    Anchor = new PointF(x, y1)
                });

                if (i % labelStep == 0 || i == n - 1)
                {
                    DrawXLabel(g, pt.Label, x, plot.Bottom + 6, Math.Max(48f, stepX * labelStep));
                }
            }

            if (fillArea && p1.Count >= 2)
            {
                DrawAreaFill(g, plot, p1, Theme.TealDeep, 110, 14);
                if (hasSecondary && p2.Count >= 2)
                {
                    DrawAreaFill(g, plot, p2, ColorTranslator.FromHtml("#2E8B7A"), 125, 18);
                }
            }

            if (p1.Count >= 2)
            {
                using (var pen1 = new Pen(Theme.TealDeep, 2.75f) { LineJoin = LineJoin.Round })
                    g.DrawLines(pen1, p1.ToArray());
            }
            if (hasSecondary && p2.Count >= 2)
            {
                using (var pen2 = new Pen(ColorTranslator.FromHtml("#2E8B7A"), 2.75f) { LineJoin = LineJoin.Round })
                    g.DrawLines(pen2, p2.ToArray());
            }

            // Subtle vertical hover crosshair
            if (_hoveredIndex >= 0 && _hoveredIndex < p1.Count)
            {
                using (var guide = new Pen(Theme.Teal, 1f) { DashStyle = DashStyle.Dot })
                    g.DrawLine(guide, p1[_hoveredIndex].X, plot.Top, p1[_hoveredIndex].X, plot.Bottom);
            }

            bool showNodes = !fillArea || n <= 12;
            for (int i = 0; i < p1.Count; i++)
            {
                bool hovered = i == _hoveredIndex;
                if (showNodes || hovered)
                {
                    DrawMarker(g, p1[i], Theme.TealDeep, hovered ? 6f : 4.2f);
                    if (hasSecondary && i < p2.Count)
                        DrawMarker(g, p2[i], ColorTranslator.FromHtml("#2E8B7A"), hovered ? 6f : 4.2f);
                }
            }
        }

        private void DrawHorizontalBarChart(Graphics g, Rectangle bounds, List<ChartPointDto> points)
        {
            int n = points.Count;
            int topPad = 10;
            int bottomPad = 12;
            int leftPad = 126;
            int rightPad = 56;

            RectangleF plot = new RectangleF(leftPad, topPad, bounds.Width - leftPad - rightPad, bounds.Height - topPad - bottomPad);
            if (plot.Width < 40 || plot.Height < 30) return;

            double maxVal = ComputeNiceMax(points.Select(p => (double)p.Value));
            float rowH = plot.Height / Math.Max(1, n);
            float barH = Math.Max(10f, Math.Min(24f, rowH * 0.56f));
            Color[] palette = Theme.ChartPalette;

            // Left baseline
            using (var axisPen = new Pen(Theme.Border, 1.5f))
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);

            for (int i = 0; i < n; i++)
            {
                ChartPointDto pt = points[i];
                float cy = plot.Top + (i * rowH) + (rowH / 2f);
                float barY = cy - (barH / 2f);
                bool hovered = i == _hoveredIndex;

                // Soft track background
                RectangleF track = new RectangleF(plot.Left + 1, barY, plot.Width, barH);
                FillRightRoundedRect(g, track, Theme.MintSoft, 5f);

                // Colored bar
                float barW = Math.Max(4f, (float)(plot.Width * ((double)pt.Value / maxVal)));
                RectangleF barRect = new RectangleF(plot.Left + 1, barY, barW, barH);
                Color barColor = palette[i % palette.Length];
                if (hovered) barColor = ControlPaint.Dark(barColor, 0.08f);
                FillRightRoundedRect(g, barRect, barColor, 5f);

                // Category label on left (truncated cleanly with ellipsis if needed)
                Rectangle labelRect = new Rectangle(2, (int)(cy - rowH / 2f), leftPad - 10, (int)rowH);
                TextRenderer.DrawText(
                    g,
                    pt.Label ?? string.Empty,
                    hovered ? Theme.CaptionBoldFont : Theme.CaptionFont,
                    labelRect,
                    Theme.Navy,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                // Value label on right
                string valText = FormatCompact((double)pt.Value);
                Rectangle valRect = new Rectangle((int)(plot.Left + barW + 8), (int)(cy - rowH / 2f), rightPad + 12, (int)rowH);
                TextRenderer.DrawText(
                    g,
                    valText,
                    Theme.CaptionBoldFont,
                    valRect,
                    Theme.Navy,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                _hitRegions.Add(new HitRegion
                {
                    Index = i,
                    Bounds = new RectangleF(2, plot.Top + i * rowH, bounds.Width - 4, rowH),
                    Anchor = new PointF(plot.Left + barW, cy)
                });
            }
        }

        private void DrawPieChart(Graphics g, Rectangle bounds, List<ChartPointDto> points, bool isDoughnut = false)
        {
            double total = points.Sum(p => Math.Max(0d, (double)p.Value));
            if (total <= 0d) return;

            int legendWidth = Math.Min(195, Math.Max(135, bounds.Width / 2 - 20));
            float availW = bounds.Width - legendWidth - 20;
            float diameter = Math.Max(80f, Math.Min(availW - 16, bounds.Height - 24));
            float radius = diameter / 2f;
            PointF center = new PointF((availW / 2f) + 6f, bounds.Height / 2f);

            Color[] palette = Theme.ChartPalette;
            float startAngle = 270f;

            for (int i = 0; i < points.Count; i++)
            {
                ChartPointDto pt = points[i];
                double val = Math.Max(0d, (double)pt.Value);
                float sweep = (float)(val / total * 360.0);
                if (sweep <= 0.1f) continue;

                bool hovered = i == _hoveredIndex;
                float r = hovered ? radius + 5f : radius;
                RectangleF pieRect = new RectangleF(center.X - r, center.Y - r, r * 2f, r * 2f);
                Color sliceColor = palette[i % palette.Length];

                using (var br = new SolidBrush(sliceColor))
                    g.FillPie(br, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweep);

                using (var whitePen = new Pen(Theme.Surface, 3f))
                    g.DrawPie(whitePen, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweep);

                _hitRegions.Add(new HitRegion
                {
                    Index = i,
                    IsPie = true,
                    PieCenter = center,
                    PieRadius = radius + 6f,
                    StartAngle = startAngle % 360f,
                    SweepAngle = sweep,
                    Anchor = center
                });

                startAngle += sweep;
            }

            if (isDoughnut)
            {
                float holeR = radius * 0.56f;
                using (var holeBrush = new SolidBrush(Theme.Surface))
                    g.FillEllipse(holeBrush, center.X - holeR, center.Y - holeR, holeR * 2f, holeR * 2f);

                string totalText = FormatCompact(total);
                string subText = string.IsNullOrWhiteSpace(_data?.PrimarySeriesName) ? "Total" : _data.PrimarySeriesName;
                Rectangle totalRect = new Rectangle((int)(center.X - holeR), (int)(center.Y - 18), (int)(holeR * 2f), 22);
                Rectangle subRect = new Rectangle((int)(center.X - holeR), (int)(center.Y + 4), (int)(holeR * 2f), 16);
                TextRenderer.DrawText(g, totalText, Theme.SectionFont, totalRect, Theme.Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, subText, Theme.CaptionFont, subRect, Theme.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            }

            // Clean stacked right-hand legend with colored dots, label, and %
            float legX = bounds.Width - legendWidth;
            int rowH = Math.Min(28, Math.Max(20, (bounds.Height - 16) / Math.Max(1, points.Count)));
            float startY = Math.Max(8f, (bounds.Height - (points.Count * rowH)) / 2f);

            for (int i = 0; i < points.Count; i++)
            {
                ChartPointDto pt = points[i];
                double pct = total > 0 ? ((double)pt.Value / total * 100.0) : 0;
                float y = startY + (i * rowH);
                bool hovered = i == _hoveredIndex;

                using (var dot = new SolidBrush(palette[i % palette.Length]))
                    g.FillEllipse(dot, legX, y + (rowH - 10) / 2f, 10, 10);

                string text = string.Format("{0} ({1:0.#}%)", pt.Label ?? "-", pct);
                Rectangle txtRect = new Rectangle((int)legX + 16, (int)y, legendWidth - 18, rowH);
                TextRenderer.DrawText(
                    g,
                    text,
                    hovered ? Theme.CaptionBoldFont : Theme.CaptionFont,
                    txtRect,
                    Theme.Navy,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private void DrawAxesAndHorizontalGrid(Graphics g, RectangleF plot, double maxVal)
        {
            const int ticks = 4;
            using (var gridPen = new Pen(ColorTranslator.FromHtml("#E6F0EC"), 1f) { DashStyle = DashStyle.Dash })
            using (var labelBrush = new SolidBrush(Theme.TextSecondary))
            {
                for (int t = 0; t <= ticks; t++)
                {
                    float y = plot.Bottom - (plot.Height * t / ticks);
                    if (t > 0)
                    {
                        g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    }
                    double v = maxVal * t / ticks;
                    string lbl = FormatCompact(v);
                    SizeF sz = g.MeasureString(lbl, Theme.CaptionFont);
                    g.DrawString(lbl, Theme.CaptionFont, labelBrush, plot.Left - sz.Width - 8, y - sz.Height / 2f);
                }
            }

            // Crisp X & Y axis lines
            using (var axisPen = new Pen(Theme.SlateBlue, 1.5f))
            {
                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            }
        }

        private static void DrawAreaFill(Graphics g, RectangleF plot, List<PointF> pts, Color color, int topAlpha, int bottomAlpha)
        {
            var poly = new List<PointF>(pts.Count + 2) { new PointF(pts[0].X, plot.Bottom) };
            poly.AddRange(pts);
            poly.Add(new PointF(pts[pts.Count - 1].X, plot.Bottom));

            using (var brush = new LinearGradientBrush(
                new PointF(0, plot.Top),
                new PointF(0, plot.Bottom),
                Color.FromArgb(topAlpha, color),
                Color.FromArgb(bottomAlpha, color)))
            {
                g.FillPolygon(brush, poly.ToArray());
            }
        }

        private static void DrawMarker(Graphics g, PointF pt, Color fill, float radius)
        {
            RectangleF rect = new RectangleF(pt.X - radius, pt.Y - radius, radius * 2f, radius * 2f);
            using (var br = new SolidBrush(fill))
                g.FillEllipse(br, rect);
            using (var pen = new Pen(Color.White, 2f))
                g.DrawEllipse(pen, rect);
        }

        private static void DrawXLabel(Graphics g, string text, float cx, float y, float maxWidth)
        {
            int w = Math.Max(40, (int)Math.Min(110f, maxWidth));
            Rectangle rect = new Rectangle((int)(cx - w / 2f), (int)y, w, 28);
            TextRenderer.DrawText(
                g,
                text ?? string.Empty,
                Theme.CaptionFont,
                rect,
                Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
        }

        private static void DrawCompactLegend(Graphics g, Rectangle bounds, IEnumerable<Tuple<string, Color, bool>> items)
        {
            float rightX = bounds.Width - 10;
            foreach (Tuple<string, Color, bool> item in items.Reverse())
            {
                Size sz = TextRenderer.MeasureText(item.Item1, Theme.CaptionFont);
                float textX = rightX - sz.Width;
                TextRenderer.DrawText(g, item.Item1, Theme.CaptionFont, new Point((int)textX, 2), Theme.TextSecondary);

                float swatchX = textX - 16;
                if (item.Item3)
                {
                    using (var pen = new Pen(item.Item2, 2.5f) { DashStyle = DashStyle.Dash })
                        g.DrawLine(pen, swatchX, 9, swatchX + 12, 9);
                }
                else
                {
                    using (var br = new SolidBrush(item.Item2))
                        g.FillEllipse(br, swatchX + 2, 4, 9, 9);
                }
                rightX = swatchX - 12;
            }
        }

        private void DrawHoverTooltip(Graphics g, Rectangle bounds, ChartPointDto pt, bool hasSecondary)
        {
            string line1 = pt.Label ?? string.Empty;
            string line2 = string.Format("{0}: {1:N2}", _data.PrimarySeriesName ?? "Value", pt.Value);
            string line3 = hasSecondary ? string.Format("{0}: {1:N2}", _data.SecondarySeriesName, pt.SecondaryValue) : null;

            Size s1 = TextRenderer.MeasureText(line1, Theme.CaptionBoldFont);
            Size s2 = TextRenderer.MeasureText(line2, Theme.CaptionFont);
            Size s3 = line3 != null ? TextRenderer.MeasureText(line3, Theme.CaptionFont) : Size.Empty;

            int boxW = Math.Max(s1.Width, Math.Max(s2.Width, s3.Width)) + 22;
            int boxH = (line3 != null ? 58 : 42);

            int x = _mousePos.X + 14;
            int y = _mousePos.Y - boxH - 8;
            if (x + boxW > bounds.Right - 6) x = _mousePos.X - boxW - 12;
            if (x < 6) x = 6;
            if (y < 6) y = _mousePos.Y + 14;
            if (y + boxH > bounds.Bottom - 6) y = bounds.Bottom - boxH - 6;

            Rectangle box = new Rectangle(x, y, boxW, boxH);
            using (GraphicsPath path = Theme.CreateRoundedRectPath(box, 7))
            {
                using (var fill = new SolidBrush(Color.FromArgb(242, Theme.Navy)))
                    g.FillPath(fill, path);
                using (var pen = new Pen(Theme.Teal, 1f))
                    g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, line1, Theme.CaptionBoldFont, new Point(x + 10, y + 6), Theme.Mint);
            TextRenderer.DrawText(g, line2, Theme.CaptionFont, new Point(x + 10, y + 22), Color.White);
            if (line3 != null)
            {
                TextRenderer.DrawText(g, line3, Theme.CaptionFont, new Point(x + 10, y + 38), Theme.TealLight);
            }
        }

        private static void FillTopRoundedRect(Graphics g, RectangleF r, Color color, float radius)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            float rad = Math.Min(radius, Math.Min(r.Width / 2f, r.Height / 2f));
            using (var path = new GraphicsPath())
            using (var br = new SolidBrush(color))
            {
                if (rad < 1f)
                {
                    g.FillRectangle(br, r);
                    return;
                }
                float d = rad * 2f;
                path.AddArc(r.Left, r.Top, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                path.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
                path.CloseFigure();
                g.FillPath(br, path);
            }
        }

        private static void FillRightRoundedRect(Graphics g, RectangleF r, Color color, float radius)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            float rad = Math.Min(radius, Math.Min(r.Width / 2f, r.Height / 2f));
            using (var path = new GraphicsPath())
            using (var br = new SolidBrush(color))
            {
                if (rad < 1f)
                {
                    g.FillRectangle(br, r);
                    return;
                }
                float d = rad * 2f;
                path.AddLine(r.Left, r.Top, r.Right - rad, r.Top);
                path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddLine(r.Right - rad, r.Bottom, r.Left, r.Bottom);
                path.CloseFigure();
                g.FillPath(br, path);
            }
        }

        private static double ComputeNiceMax(IEnumerable<double> values)
        {
            double max = values.Any() ? values.Max() : 0d;
            if (max <= 0d) return 10d;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(max)));
            double norm = max / mag;
            double nice = norm <= 1.2 ? 1.2 : (norm <= 2 ? 2 : (norm <= 5 ? 5 : 10));
            return nice * mag;
        }

        private static string FormatCompact(double value)
        {
            double abs = Math.Abs(value);
            if (abs >= 1_000_000) return (value / 1_000_000d).ToString("0.#") + "M";
            if (abs >= 1_000) return (value / 1_000d).ToString("0.#") + "k";
            return Math.Abs(value - Math.Round(value)) < 0.01 ? value.ToString("0") : value.ToString("0.#");
        }
    }
}
