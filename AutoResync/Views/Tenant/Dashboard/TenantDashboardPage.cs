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
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
using AutoResync.Themes;
using AutoResync.Views.Tenant.Loyalty;

namespace AutoResync.Views.Tenant.Dashboard
{
    /// <summary>
    /// Role-scoped Tenant Dashboard rendering only the KPIs and BI graphs
    /// relevant and authorized for the signed-in user's role (Owner sees overall business BI).
    /// </summary>
    public partial class TenantDashboardPage : UserControl, IModuleView
    {
        private readonly ApiClient _apiClient;
        private readonly BiApiService _biService;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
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

        public TenantDashboardPage(ApiClient apiClient, Action<string, ToastLevel> notify = null) : this()
        {
            _apiClient = apiClient;
            _biService = new BiApiService(apiClient);
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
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
                foreach (DashboardChartItemDto chartItem in dashboard.Charts ?? new List<DashboardChartItemDto>())
                {
                    var card = new BiChartCard();
                    bool isCombo = string.Equals(chartItem.ChartType, "Combo", StringComparison.OrdinalIgnoreCase);
                    SeriesChartType chartType = isCombo ? SeriesChartType.Column : ParseChartType(chartItem.ChartType);
                    card.RenderChart(chartItem.Data, chartType, isColumnLineCombo: isCombo);
                    BiChartResponseDto capturedChart = chartItem.Data;
                    card.AttachInteractiveClick(
                        () => ShowChartDetailModal(capturedChart),
                        (pt, idx) => ShowChartDetailModal(capturedChart, pt));
                    flpCharts.Controls.Add(card);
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
                    Col4 = string.Format("Range: {0:MMMM dd, yyyy} to {1:MMMM dd, yyyy}", dtStart.Value.Date, dtEnd.Value.Date)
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

            string kpiSummary = string.Format(
                "{0}: {1} — {2} ({3:MMMM dd, yyyy} to {4:MMMM dd, yyyy})",
                kpi.Title,
                kpi.Value,
                kpi.Subtitle ?? "Current Period",
                dtStart.Value.Date,
                dtEnd.Value.Date);

            using (var dlg = new DrilldownTableModal(
                kpi.Title + " - Overall Information",
                new[] { "Item / Period", "Metric", "Value / Info", "Source / Context" },
                rows,
                kpiSummary))
            {
                dlg.ShowDialog(FindForm());
            }
        }

        private static bool IsCallerOwner
        {
            get
            {
                if (UserSession.Roles == null) return false;
                foreach (string r in UserSession.Roles)
                {
                    if (string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
        }

        private static bool CanCreatePromotion
        {
            get
            {
                if (UserSession.IsStarterPlan || UserSession.Roles == null) return false;
                foreach (string r in UserSession.Roles)
                {
                    if (string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private void ShowChartDetailModal(BiChartResponseDto chart, ChartPointDto selectedPoint = null)
        {
            if (chart == null) return;
            var points = chart.Points ?? new List<ChartPointDto>();
            decimal totalVal = 0m;
            foreach (ChartPointDto p in points)
            {
                if (p.Value > 0m) totalVal += p.Value;
            }

            var rows = new List<PlatformKpiDetailRowDto>();
            foreach (ChartPointDto pt in points)
            {
                string additional;
                if (!string.IsNullOrWhiteSpace(chart.SecondarySeriesName))
                {
                    additional = string.Format("{0}: {1:N2}", chart.SecondarySeriesName, pt.SecondaryValue);
                }
                else if (pt.Percentage > 0)
                {
                    additional = string.Format("{0:0.#}% of total", pt.Percentage);
                }
                else if (totalVal > 0m)
                {
                    additional = string.Format("{0:0.#}% of total", (double)(pt.Value / totalVal) * 100.0);
                }
                else
                {
                    additional = "-";
                }

                rows.Add(new PlatformKpiDetailRowDto
                {
                    Col1 = pt.Label,
                    Col2 = chart.PrimarySeriesName ?? "Value",
                    Col3 = pt.Value.ToString("N2"),
                    Col4 = additional
                });
            }

            string col4Header = !string.IsNullOrWhiteSpace(chart.SecondarySeriesName)
                ? chart.SecondarySeriesName
                : "Share of Total";

            string pointHighlight = selectedPoint != null
                ? string.Format("{0}: {1:N2}{2}",
                    selectedPoint.Label,
                    selectedPoint.Value,
                    !string.IsNullOrWhiteSpace(chart.SecondarySeriesName)
                        ? string.Format(" ({0}: {1:N2})", chart.SecondarySeriesName, selectedPoint.SecondaryValue)
                        : string.Empty)
                : null;

            BiRecommendedActionDto discountRec = null;
            if (chart.Recommendations != null)
            {
                foreach (BiRecommendedActionDto rec in chart.Recommendations)
                {
                    if (string.Equals(rec.ActionKey, "CreateDiscount", StringComparison.OrdinalIgnoreCase))
                    {
                        discountRec = rec;
                        break;
                    }
                }
            }

            Action onCreatePromo = CanCreatePromotion
                ? (Action)(() => OpenCreatePromotionModal(chart, discountRec, selectedPoint))
                : null;

            Action<BiRecommendedActionDto> onRecSelected = CanCreatePromotion
                ? (Action<BiRecommendedActionDto>)(rec =>
                {
                    if (rec != null && string.Equals(rec.ActionKey, "CreateDiscount", StringComparison.OrdinalIgnoreCase))
                    {
                        OpenCreatePromotionModal(chart, rec, selectedPoint);
                    }
                })
                : null;

            using (var dlg = new DrilldownTableModal(
                (chart.Title ?? "Chart") + " - Full Breakdown",
                new[] { "Category / Period", "Primary Metric", "Value", col4Header },
                rows,
                string.IsNullOrWhiteSpace(chart.CurrentAnalysis) ? chart.Subtitle : chart.CurrentAnalysis,
                chart.WhatItRepresents,
                chart.Observations,
                chart.Recommendations,
                onRecSelected,
                pointHighlight,
                onCreatePromo,
                IsCallerOwner ? "Create Promotion" : "Propose Promotion"))
            {
                dlg.ShowDialog(FindForm());
            }
        }

        private void OpenCreatePromotionModal(BiChartResponseDto chart, BiRecommendedActionDto rec, ChartPointDto selectedPoint)
        {
            if (_apiClient == null) return;

            bool isOwner = IsCallerOwner;
            string modalTitle = isOwner ? "Create Discount Promotion" : "Propose Discount Promotion";
            string saveBtn = isOwner ? "Create" : "Submit proposal";
            string infoBanner = isOwner
                ? "This promotion is backed by Business Intelligence and will be approved automatically."
                : "This promotion proposal will be sent to the Owner for approval.";

            string biBasis = ResolveBiBasisFromChart(chart, rec);
            string finding = rec != null && !string.IsNullOrWhiteSpace(rec.BiFinding)
                ? rec.BiFinding
                : (!string.IsNullOrWhiteSpace(chart?.CurrentAnalysis) ? chart.CurrentAnalysis : (chart?.Subtitle ?? string.Empty));

            if (selectedPoint != null && !string.IsNullOrWhiteSpace(selectedPoint.Label))
            {
                string ptNote = string.Format("Selected chart point: {0} ({1:N2}).", selectedPoint.Label, selectedPoint.Value);
                finding = string.IsNullOrWhiteSpace(finding) ? ptNote : ptNote + " " + finding;
            }

            var prefill = new DiscountPromotionDto
            {
                PromoCode = rec != null && !string.IsNullOrWhiteSpace(rec.SuggestedPromoCode)
                    ? rec.SuggestedPromoCode
                    : "PROMO-" + DateTime.Now.ToString("MMdd"),
                Name = rec != null && !string.IsNullOrWhiteSpace(rec.SuggestedName)
                    ? rec.SuggestedName
                    : (selectedPoint != null ? selectedPoint.Label + " Promo" : (chart?.Title ?? "BI") + " Promo"),
                DiscountValue = rec != null && rec.SuggestedDiscountValue >= 1m && rec.SuggestedDiscountValue <= 100m
                    ? rec.SuggestedDiscountValue
                    : 10m,
                MinimumSpend = rec != null ? rec.SuggestedMinimumSpend : null,
                EligibilityCriteria = rec != null && !string.IsNullOrWhiteSpace(rec.TargetCustomerSegment)
                    ? rec.TargetCustomerSegment
                    : "All Customers",
                ValidFrom = DateTime.Today,
                ValidUntil = DateTime.Today.AddMonths(2),
                BiBasis = biBasis,
                BiFinding = finding
            };

            var crudService = new TenantCrudApiService<DiscountPromotionDto>(_apiClient, "api/retention/discounts");
            using (var modal = new DiscountPromotionModal(
                modalTitle,
                saveBtn,
                infoBanner,
                prefill,
                async payload => { await crudService.CreateAsync(payload); },
                isEdit: false))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke(
                        isOwner ? "Discount promotion created and activated." : "Discount promotion proposal submitted for Owner approval.",
                        ToastLevel.Success);
                }
            }
        }

        private static string ResolveBiBasisFromChart(BiChartResponseDto chart, BiRecommendedActionDto rec)
        {
            if (rec != null && !string.IsNullOrWhiteSpace(rec.BiBasis))
                return rec.BiBasis;

            string title = chart?.Title ?? string.Empty;
            if (title.IndexOf("Branch", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Branch Performance";
            if (title.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("Customer", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Customer Retention Rate";
            if (title.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("Complaint", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Customer Feedback & Complaints";
            if (title.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("Mechanic", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Repair Volume & Workload";
            return "Sales Performance (Revenue Trend)";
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
                case "Area": return SeriesChartType.Area;
                case "Line": return SeriesChartType.Line;
                case "Doughnut": return SeriesChartType.Doughnut;
                case "Pie": return SeriesChartType.Pie;
                case "Bar": return SeriesChartType.Bar;
                default: return SeriesChartType.Column;
            }
        }

        private void AddKpiCard(string title, string value, string subtitle, Color accent, Action onClick)
        {
            var card = new Panel
            {
                Size = new Size(218, 122),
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

            card.Controls.Add(new Label { Text = title, ForeColor = Theme.TextSecondary, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 10), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = value, ForeColor = Theme.TextPrimary, Font = Theme.TitleFont, AutoSize = true, Location = new Point(14, 28), BackColor = Color.Transparent, Cursor = Cursors.Hand });
            var lblSub = new Label
            {
                Text = subtitle,
                ForeColor = Theme.TextSecondary,
                Font = Theme.CaptionFont,
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(16, 62),
                Size = new Size(188, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblSub);
            card.Controls.Add(new Label { Text = "View details \u25B8", ForeColor = accent, Font = Theme.CaptionFont, AutoSize = true, Location = new Point(16, 98), BackColor = Color.Transparent, Cursor = Cursors.Hand });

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
