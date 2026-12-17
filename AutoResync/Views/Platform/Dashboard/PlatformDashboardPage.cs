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
using AutoResync.Services.Api;
using AutoResync.Themes;

namespace AutoResync.Views.Platform.Dashboard
{
    public partial class PlatformDashboardPage : UserControl, IModuleView
    {
        private readonly ApiClient _apiClient;

        public PlatformDashboardPage()
        {
            InitializeComponent();
            DoubleBuffered = true;
            SizeChanged += (s, e) => ReflowDashboardCards();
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

        public PlatformDashboardPage(ApiClient apiClient) : this()
        {
            _apiClient = apiClient;
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null)
            {
                return;
            }

            lblError.Visible = false;
            try
            {
                PlatformOverviewDto data = await _apiClient.GetJsonAsync<PlatformOverviewDto>("api/platform/overview");
                var details = data.KpiDetails ?? new Dictionary<string, List<PlatformKpiDetailRowDto>>();

                flpKpis.Controls.Clear();
                AddClickableKpiCard("Total Companies", data.TotalTenants.ToString("N0"), "Registered tenants", AppTheme.Primary,
                    () => ShowDetailModal("Total Companies", new[] { "Company", "Business Email", "Status", "Created" }, GetRows(details, "TotalTenants")));
                AddClickableKpiCard("Active Companies", data.ActiveTenants.ToString("N0"), "Provisioned & active", AppTheme.Success,
                    () => ShowDetailModal("Active Companies", new[] { "Company", "Business Email", "Contact", "Created" }, GetRows(details, "ActiveTenants")));
                AddClickableKpiCard("Suspended Companies", data.SuspendedTenants.ToString("N0"), "Temporarily suspended", AppTheme.Warning,
                    () => ShowDetailModal("Suspended Companies", new[] { "Company", "Reason", "Business Email", "Suspended On" }, GetRows(details, "SuspendedTenants")));
                AddClickableKpiCard("Active Subscriptions", data.ActiveSubscriptions.ToString("N0"), "Current active plans", AppTheme.Primary,
                    () => ShowDetailModal("Active Subscriptions", new[] { "Company", "Plan", "Billing & Price", "End Date" }, GetRows(details, "ActiveSubscriptions")));
                AddClickableKpiCard("Expiring Soon", data.ExpiringSoonSubscriptions.ToString("N0"), "Within next 14 days", AppTheme.Danger,
                    () => ShowDetailModal("Subscriptions Expiring Soon (14 Days)", new[] { "Company", "Plan", "Billing", "End Date" }, GetRows(details, "ExpiringSoonSubscriptions")));
                AddClickableKpiCard("Subscription Revenue", string.Format("\u20B1{0:N2}", data.TotalSubscriptionRevenue), "Completed payments", AppTheme.Success,
                    () => ShowDetailModal("Completed Subscription Payments", new[] { "Reference", "Company", "Amount & Method", "Paid Date" }, GetRows(details, "TotalSubscriptionRevenue")));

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
                foreach (DashboardChartItemDto chartItem in data.Charts ?? new List<DashboardChartItemDto>())
                {
                    var card = new BiChartCard();
                    int slot = chartIdx % sixChartTypes.Length;
                    card.RenderChart(chartItem.Data, sixChartTypes[slot], isColumnLineCombo: slot == 5);
                    card.Cursor = Cursors.Hand;

                    DashboardChartItemDto captured = chartItem;
                    EventHandler onClick = (s, e) => ShowChartDetailModal(captured.Data);
                    AttachClickRecursive(card, onClick);

                    flpCharts.Controls.Add(card);
                    chartIdx++;
                }

                ReflowDashboardCards();
            }
            catch (Exception ex)
            {
                lblError.Text = "Error: " + ex.Message;
                lblError.Visible = true;
            }
        }

        private static List<PlatformKpiDetailRowDto> GetRows(Dictionary<string, List<PlatformKpiDetailRowDto>> dict, string key)
        {
            List<PlatformKpiDetailRowDto> rows;
            return dict.TryGetValue(key, out rows) && rows != null ? rows : new List<PlatformKpiDetailRowDto>();
        }

        private void AddClickableKpiCard(string title, string value, string subtitle, Color accent, Action onClick)
        {
            var card = new Panel
            {
                Size = new Size(228, 114),
                BackColor = AppTheme.Surface,
                Margin = new Padding(0, 0, 14, 14),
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
            card.Controls.Add(new Label { Text = value, Font = Theme.TitleFont, ForeColor = Theme.TextPrimary, AutoSize = true, Location = new Point(14, 32), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = subtitle, ForeColor = Theme.TextMuted, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 68), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = "View details \u25B8", ForeColor = accent, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 90), BackColor = Color.Transparent, Cursor = Cursors.Hand });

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

        private static void AttachClickRecursive(Control root, EventHandler handler)
        {
            root.Cursor = Cursors.Hand;
            root.Click += handler;
            foreach (Control child in root.Controls)
            {
                AttachClickRecursive(child, handler);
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
                    Col4 = chart.Subtitle ?? string.Empty
                });
            }
            ShowDetailModal(chart.Title + " - Full Breakdown", new[] { "Category / Period", "Metric", "Value", "Notes" }, rows);
        }

        private void ShowDetailModal(string title, string[] headers, List<PlatformKpiDetailRowDto> rows)
        {
            using (var dlg = new DrilldownTableModal(title, headers, rows))
            {
                dlg.ShowDialog(FindForm());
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
    }
}
