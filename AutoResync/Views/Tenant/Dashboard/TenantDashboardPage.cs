using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AutoResync.Controls.Charts;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.BusinessIntelligence;
using AutoResync.Services.Tenant;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Dashboard
{
    /// <summary>
    /// Role-scoped Tenant Dashboard rendering only the KPIs and BI graphs
    /// relevant and authorized for the signed-in user's role (Owner sees overall business BI).
    /// </summary>
    public partial class TenantDashboardPage : UserControl, IModuleView
    {
        private readonly BiApiService _biService;
        private readonly TenantLookupService _lookups;
        private bool _branchesLoaded;
        private bool _isLoading;

        public TenantDashboardPage()
        {
            InitializeComponent();
            DoubleBuffered = true;
            dtStart.Value = DateTime.Today.AddMonths(-6);
            dtEnd.Value = DateTime.Today;
            cboBranch.Items.Add(new LookupItem { Value = "", Label = "All Authorized Branches" });
            cboBranch.SelectedIndex = 0;
            cboPeriod.SelectedIndex = 2;
            flpFilters.Paint += FlpFilters_Paint;
            SizeChanged += (s, e) => ReflowDashboardCards();
        }

        private void FlpFilters_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var canvas = new SolidBrush(Theme.CanvasBackground))
                e.Graphics.FillRectangle(canvas, flpFilters.ClientRectangle);

            Rectangle card = new Rectangle(0, 0, Math.Max(1, flpFilters.Width - 1), Math.Max(1, flpFilters.Height - 1));
            using (var path = Theme.CreateRoundedRectPath(card, 8))
            {
                using (var fill = new SolidBrush(Theme.Surface))
                    e.Graphics.FillPath(fill, path);
                using (var border = new Pen(Color.FromArgb(214, 228, 224), 1f))
                    e.Graphics.DrawPath(border, path);
            }
        }

        private void ReflowDashboardCards()
        {
            int avail = Math.Max(320, pnlScrollHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);

            int kpiCols = avail >= 1040 ? 4 : (avail >= 740 ? 3 : (avail >= 480 ? 2 : 1));
            int kpiW = Math.Max(210, (avail - (kpiCols * 14)) / kpiCols);
            foreach (Control c in flpKpis.Controls) c.Width = kpiW;

            int chartCols = avail >= 860 ? 2 : 1;
            int chartW = Math.Max(340, (avail - (chartCols * 14)) / chartCols);
            foreach (Control c in flpCharts.Controls)
            {
                c.Width = chartW;
                c.Height = chartCols == 1 ? 330 : 315;
            }
        }

        public TenantDashboardPage(ApiClient apiClient) : this()
        {
            _biService = new BiApiService(apiClient);
            _lookups = new TenantLookupService(apiClient);
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _biService == null || _isLoading) return;
            _isLoading = true;
            pnlError.Visible = false;
            try
            {
                if (!_branchesLoaded)
                {
                    _branchesLoaded = true;
                    try
                    {
                        foreach (LookupItem b in await _lookups.GetBranchesAsync())
                        {
                            cboBranch.Items.Add(b);
                        }
                    }
                    catch { }
                }

                int? branchId = null;
                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                int parsedBranch;
                if (selectedBranch != null && int.TryParse(selectedBranch.Value, out parsedBranch))
                {
                    branchId = parsedBranch;
                }

                string period = cboPeriod.SelectedItem != null ? cboPeriod.SelectedItem.ToString().ToLowerInvariant() : "monthly";
                RoleDashboardResponseDto dashboard = await _biService.GetRoleDashboardAsync(dtStart.Value.Date, dtEnd.Value.Date, branchId, period);

                lblTitle.Text = string.IsNullOrWhiteSpace(dashboard.Title) ? "Dashboard" : dashboard.Title;
                lblSubtitle.Text = dashboard.Subtitle ?? string.Empty;

                lblBranch.Visible = dashboard.CanFilterByBranch;
                cboBranch.Visible = dashboard.CanFilterByBranch;

                flpKpis.Controls.Clear();
                foreach (DashboardKpiCardDto card in dashboard.Kpis ?? new List<DashboardKpiCardDto>())
                {
                    DashboardKpiCardDto capturedKpi = card;
                    AddKpiCard(card.Title, card.Value, card.Subtitle, ResolveAccent(card.Accent), () => ShowKpiDetailModal(capturedKpi, dashboard));
                }

                flpCharts.Controls.Clear();
                // 6 chart styles matching reference: Column, Pie, Line, Bar (Horizontal), Area, Column-Line Combo
                SeriesChartType[] sixChartTypes = new[]
                {
                    SeriesChartType.Column,
                    SeriesChartType.Pie,
                    SeriesChartType.Line,
                    SeriesChartType.Bar,
                    SeriesChartType.Area,
                    SeriesChartType.Column
                };
                int chartIdx = 0;
                foreach (DashboardChartItemDto chartItem in dashboard.Charts ?? new List<DashboardChartItemDto>())
                {
                    var card = new BiChartCard();
                    int slot = chartIdx % sixChartTypes.Length;
                    card.RenderChart(chartItem.Data, sixChartTypes[slot], isColumnLineCombo: slot == 5);
                    BiChartResponseDto capturedChart = chartItem.Data;
                    AttachClickRecursive(card, (s, e) => ShowChartDetailModal(capturedChart));
                    flpCharts.Controls.Add(card);
                    chartIdx++;
                }

                ReflowDashboardCards();
            }
            catch (Exception ex)
            {
                lblError.Text = ex.Message;
                pnlError.Visible = true;
            }
            finally
            {
                _isLoading = false;
            }
        }

        private async void BtnApply_Click(object sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private async void BtnClear_Click(object sender, EventArgs e)
        {
            dtStart.Value = DateTime.Today.AddMonths(-6);
            dtEnd.Value = DateTime.Today;
            if (cboBranch.Items.Count > 0) cboBranch.SelectedIndex = 0;
            cboPeriod.SelectedIndex = 2;
            await RefreshDataAsync();
        }

        private static void AttachClickRecursive(Control root, EventHandler handler)
        {
            root.Cursor = Cursors.Hand;
            root.Click += handler;
            foreach (Control child in root.Controls)
            {
                AttachClickRecursive(child, handler);
            }
        }

        private void ShowKpiDetailModal(DashboardKpiCardDto kpi, RoleDashboardResponseDto dashboard)
        {
            var rows = new List<PlatformKpiDetailRowDto>
            {
                new PlatformKpiDetailRowDto
                {
                    Col1 = kpi.Title,
                    Col2 = kpi.Value,
                    Col3 = kpi.Subtitle ?? "Current Period",
                    Col4 = string.Format("Range: {0:MM-dd-yyyy} to {1:MM-dd-yyyy}", dtStart.Value.Date, dtEnd.Value.Date)
                }
            };

            if (dashboard.Charts != null)
            {
                foreach (DashboardChartItemDto ch in dashboard.Charts)
                {
                    if (ch.Data == null || ch.Data.Points == null) continue;
                    string chTitle = ch.Data.Title ?? string.Empty;
                    string kpiTitle = kpi.Title ?? string.Empty;
                    bool matches =
                        (kpiTitle.IndexOf("Revenue", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Job", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Customer", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Branch", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Branch", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Mechanic", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Mechanic", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (kpiTitle.IndexOf("Rating", StringComparison.OrdinalIgnoreCase) >= 0 && chTitle.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0);

                    if (matches)
                    {
                        foreach (ChartPointDto pt in ch.Data.Points)
                        {
                            rows.Add(new PlatformKpiDetailRowDto
                            {
                                Col1 = pt.Label,
                                Col2 = ch.Data.PrimarySeriesName ?? "Value",
                                Col3 = pt.Value.ToString("N2"),
                                Col4 = ch.Data.Title ?? string.Empty
                            });
                        }
                    }
                }
            }

            using (var dlg = new DrilldownTableModal(
                kpi.Title + " - Overall Information",
                new[] { "Item / Period", "Metric", "Value / Info", "Source / Context" },
                rows))
            {
                dlg.ShowDialog(FindForm());
            }
        }

        private void ShowChartDetailModal(BiChartResponseDto chart)
        {
            if (chart == null) return;
            var rows = new List<PlatformKpiDetailRowDto>();
            foreach (ChartPointDto pt in chart.Points ?? new List<ChartPointDto>())
            {
                rows.Add(new PlatformKpiDetailRowDto
                {
                    Col1 = pt.Label,
                    Col2 = chart.PrimarySeriesName ?? "Value",
                    Col3 = pt.Value.ToString("N2"),
                    Col4 = !string.IsNullOrWhiteSpace(chart.SecondarySeriesName)
                        ? string.Format("{0}: {1:N2}", chart.SecondarySeriesName, pt.SecondaryValue)
                        : (chart.Subtitle ?? string.Empty)
                });
            }

            using (var dlg = new DrilldownTableModal(
                (chart.Title ?? "Chart") + " - Full Breakdown",
                new[] { "Category / Period", "Primary Metric", "Value", "Additional Info" },
                rows))
            {
                dlg.ShowDialog(FindForm());
            }
        }

        private static Color ResolveAccent(string accent)
        {
            switch (accent)
            {
                case "Success": return AppTheme.Success;
                case "Warning": return AppTheme.Warning;
                case "Danger": return AppTheme.Danger;
                default: return AppTheme.Primary;
            }
        }

        private static SeriesChartType ParseChartType(string chartType)
        {
            switch (chartType)
            {
                case "Line": return SeriesChartType.Line;
                case "Doughnut": return SeriesChartType.Doughnut;
                case "Bar": return SeriesChartType.Bar;
                default: return SeriesChartType.Column;
            }
        }

        private void AddKpiCard(string title, string value, string subtitle, Color accent, Action onClick)
        {
            var card = new Panel
            {
                Size = new Size(218, 108),
                BackColor = AppTheme.Surface,
                Margin = new Padding(0, 0, 12, 12),
                Cursor = Cursors.Hand
            };
            bool hovered = false;
            ThemeManager.EnableDoubleBuffering(card);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                using (var path = Theme.CreateRoundedRectPath(rect, Theme.RadiusMD))
                {
                    using (var fill = new SolidBrush(hovered ? Theme.MintSoft : Theme.Surface))
                        e.Graphics.FillPath(fill, path);
                    e.Graphics.SetClip(path);
                    using (var brush = new SolidBrush(accent))
                        e.Graphics.FillRectangle(brush, 0, 0, 5, card.Height);
                    e.Graphics.ResetClip();
                    using (var pen = new Pen(hovered ? accent : Theme.Border, hovered ? 1.5f : 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            card.Controls.Add(new Label { Text = title, ForeColor = Theme.TextSecondary, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 12), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = value, ForeColor = Theme.TextPrimary, Font = Theme.TitleFont, AutoSize = true, Location = new Point(14, 32), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = subtitle, ForeColor = Theme.TextMuted, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 68), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = "View details \u25B8", ForeColor = accent, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 88), BackColor = Color.Transparent, Cursor = Cursors.Hand });

            EventHandler enter = (s, e) => { hovered = true; card.Invalidate(); };
            EventHandler leave = (s, e) => { hovered = false; card.Invalidate(); };
            EventHandler click = (s, e) => onClick?.Invoke();

            card.MouseEnter += enter;
            card.MouseLeave += leave;
            card.Click += click;
            foreach (Control child in card.Controls)
            {
                child.MouseEnter += enter;
                child.MouseLeave += leave;
                child.Click += click;
            }

            flpKpis.Controls.Add(card);
        }
    }
}
