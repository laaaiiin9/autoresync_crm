using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AutoResync.Controls.Charts;
using AutoResync.Controls.Common;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.Controls.Tables;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.BusinessIntelligence;
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
using AutoResync.Services.Validation;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Loyalty
{
    /// <summary>
    /// Hybrid BI-Driven Customer Retention module combining:
    /// - Compact Live BI Strip (4 clickable mini-KPI cards with live chart/breakdown popups)
    /// - Tab 1: Loyalty Programs (BI Basis + Validity Dates + Owner Approval Workflow)
    /// - Tab 2: Customers (paginated balances, award points with reason, redeem to repair job)
    /// - Tab 3: Discount Management (BI Basis + Owner Approval Workflow; Apply moved to Repair Jobs)
    /// </summary>
    public partial class RetentionPage : UserControl, IModuleView
    {
        private readonly ApiClient _apiClient;
        private readonly BiApiService _biService;
        private readonly Action<string, ToastLevel> _notify;
        private readonly LoyaltyPage _loyaltyTabPage;
        private readonly CustomerLoyaltyTabPage _customersTabPage;
        private readonly DiscountManagementTabPage _discountsTabPage;
        private readonly BiChartCard _retentionLineChart;
        private readonly DateTimePicker _dtStart;
        private readonly DateTimePicker _dtEnd;
        private readonly ComboBox _cboPeriod;

        private RetentionBiSnapshotDto _latestSnapshot;

        public RetentionPage()
        {
            InitializeComponent();
        }

        public RetentionPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _biService = new BiApiService(apiClient);
            _notify = notify;

            _loyaltyTabPage = new LoyaltyPage(apiClient, notify, GetOrFetchSnapshotAsync, OpenBiChartPopupAsync) { Dock = DockStyle.Fill };
            tabLoyalty.Controls.Add(_loyaltyTabPage);

            _customersTabPage = new CustomerLoyaltyTabPage(apiClient, notify) { Dock = DockStyle.Fill };
            tabCustomers.Controls.Add(_customersTabPage);

            _discountsTabPage = new DiscountManagementTabPage(apiClient, notify, GetOrFetchSnapshotAsync, OpenBiChartPopupAsync) { Dock = DockStyle.Fill };
            tabDiscounts.Controls.Add(_discountsTabPage);

            // Enable scrolling so the KPI strip, full-width trend chart, and full-height tables are ALWAYS visible
            AutoScroll = true;

            var filterBar = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                BackColor = Theme.Surface,
                MinimumSize = new Size(0, 56),
                Padding = new Padding(16, 10, 16, 10),
                Margin = new Padding(0, 4, 0, 8)
            };
            filterBar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var c = new SolidBrush(Theme.CanvasBackground)) e.Graphics.FillRectangle(c, filterBar.ClientRectangle);
                Rectangle rect = new Rectangle(0, 0, Math.Max(1, filterBar.Width - 1), Math.Max(1, filterBar.Height - 1));
                using (var path = Theme.CreateRoundedRectPath(rect, 8))
                {
                    using (var fill = new SolidBrush(Theme.Surface)) e.Graphics.FillPath(fill, path);
                    using (var border = new Pen(Color.FromArgb(214, 228, 224), 1f)) e.Graphics.DrawPath(border, path);
                }
            };

            var lblFrom = new Label { Text = "From:", AutoSize = true, ForeColor = Theme.TextSecondary, Margin = new Padding(0, 8, 6, 4) };
            _dtStart = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "MMMM dd, yyyy", Size = new Size(168, 28), Margin = new Padding(0, 4, 16, 4), Value = DateTime.Today.AddMonths(-6) };
            var lblTo = new Label { Text = "To:", AutoSize = true, ForeColor = Theme.TextSecondary, Margin = new Padding(0, 8, 6, 4) };
            _dtEnd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "MMMM dd, yyyy", Size = new Size(168, 28), Margin = new Padding(0, 4, 16, 4), Value = DateTime.Today };
            var lblPeriod = new Label { Text = "Period:", AutoSize = true, ForeColor = Theme.TextSecondary, Margin = new Padding(0, 8, 6, 4) };
            _cboPeriod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(116, 28), Margin = new Padding(0, 4, 16, 4) };
            _cboPeriod.Items.AddRange(new object[] { "Daily", "Weekly", "Monthly", "Yearly" });
            _cboPeriod.SelectedIndex = 2;

            var btnApplyFilter = new Button { Name = "btnApplyRetentionFilter", Text = "Apply Filters", Size = new Size(116, 32), Margin = new Padding(0, 2, 8, 2), Cursor = Cursors.Hand };
            btnApplyFilter.Click += async (s, e) => await RenderRetentionLineChartAsync();
            var btnClearFilter = new Button { Name = "btnClearRetentionFilter", Text = "Clear", Size = new Size(76, 32), Margin = new Padding(0, 2, 0, 2), Cursor = Cursors.Hand };
            btnClearFilter.Click += async (s, e) =>
            {
                _dtStart.Value = DateTime.Today.AddMonths(-6);
                _dtEnd.Value = DateTime.Today;
                _cboPeriod.SelectedIndex = 2;
                await RenderRetentionLineChartAsync();
            };

            filterBar.Controls.AddRange(new Control[] { lblFrom, _dtStart, lblTo, _dtEnd, lblPeriod, _cboPeriod, btnApplyFilter, btnClearFilter });

            var chartHost = new Panel
            {
                Dock = DockStyle.Top,
                Height = 215,
                BackColor = Theme.CanvasBackground,
                Padding = new Padding(0, 6, 0, 10)
            };
            _retentionLineChart = new BiChartCard { Dock = DockStyle.Fill, Margin = new Padding(0) };
            chartHost.Controls.Add(_retentionLineChart);

            // Give tabControl a guaranteed tall workspace so DataGridView rows are never squeezed to 0px
            tabControl.Dock = DockStyle.Top;
            tabControl.Height = 520;
            tabControl.MinimumSize = new Size(0, 480);

            int tabIdx = Controls.IndexOf(tabControl);
            Controls.Add(chartHost);
            Controls.Add(filterBar);
            if (tabIdx >= 0)
            {
                Controls.SetChildIndex(chartHost, tabIdx + 1);
                Controls.SetChildIndex(filterBar, tabIdx + 2);
            }

            tabControl.SelectedIndexChanged += async (s, e) =>
            {
                if (tabControl.SelectedTab == tabCustomers)
                    await _customersTabPage.RefreshDataAsync();
                else if (tabControl.SelectedTab == tabDiscounts)
                    await _discountsTabPage.RefreshDataAsync();
                else if (tabControl.SelectedTab == tabLoyalty)
                    await _loyaltyTabPage.RefreshDataAsync();
            };
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null) return;
            await RefreshBiStripAsync();
            if (_loyaltyTabPage != null)
                await _loyaltyTabPage.RefreshDataAsync();
        }

        private async Task<RetentionBiSnapshotDto> GetOrFetchSnapshotAsync()
        {
            if (_latestSnapshot == null)
            {
                _latestSnapshot = await _apiClient.GetJsonAsync<RetentionBiSnapshotDto>("api/retention/bi-snapshot");
            }
            return _latestSnapshot;
        }

        private async Task RefreshBiStripAsync()
        {
            try
            {
                _latestSnapshot = await _apiClient.GetJsonAsync<RetentionBiSnapshotDto>("api/retention/bi-snapshot");
                if (_latestSnapshot == null) return;

                flpBiStrip.Controls.Clear();
                AddMiniBiCard(
                    "Returning Customer Rate",
                    _latestSnapshot.ReturningCustomerRatePercent.ToString("0.0") + "%",
                    string.Format("{0} returning vs {1} one-time", _latestSnapshot.ReturningCustomersCount, _latestSnapshot.OneTimeCustomersCount),
                    AppTheme.Primary,
                    () => _ = OpenBiChartPopupAsync("Customer Retention Rate"));

                AddMiniBiCard(
                    "Inactive / At-Risk (90+ Days)",
                    _latestSnapshot.InactiveCustomers90DaysCount.ToString("N0"),
                    string.Format("Click to send Win-Back emails ({0} total)", _latestSnapshot.TotalCustomersCount),
                    AppTheme.Warning,
                    () => _ = HandleSendWinBackEmailsAsync());

                AddMiniBiCard(
                    "30-Day Sales Revenue",
                    "\u20B1" + _latestSnapshot.Sales30Days.ToString("N0"),
                    "Completed payments (last 30 days)",
                    AppTheme.Success,
                    () => _ = OpenBiChartPopupAsync("Sales Performance (Revenue Trend)"));

                AddMiniBiCard(
                    "Open Complaints / Avg Rating",
                    string.Format("{0}  |  {1:0.0} \u2605", _latestSnapshot.OpenComplaintsCount, _latestSnapshot.AverageRating),
                    "Unresolved complaints & satisfaction",
                    _latestSnapshot.OpenComplaintsCount > 0 ? AppTheme.Danger : AppTheme.Success,
                    () => _ = OpenBiChartPopupAsync("Customer Feedback & Complaints"));

                await RenderRetentionLineChartAsync();
            }
            catch
            {
                // Keep UI resilient if BI snapshot fails
            }
        }

        private async Task HandleSendWinBackEmailsAsync()
        {
            int count = _latestSnapshot != null ? _latestSnapshot.InactiveCustomers90DaysCount : 0;
            DialogResult choice = MessageBox.Show(
                FindForm(),
                string.Format(
                    "Send a friendly \"We miss you! Bring your vehicle in for a free checkup + 10% off\" win-back email to {0} customer(s) inactive for 90+ days?\r\n\r\nClick Yes to send Win-Back emails, or No to view the Retention BI chart instead.",
                    count),
                "90+ Day Inactive Win-Back Campaign",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (choice == DialogResult.No)
            {
                await OpenBiChartPopupAsync("Customer Retention Rate");
                return;
            }
            if (choice != DialogResult.Yes) return;

            try
            {
                EmailCampaignResultDto res = await _apiClient.PostJsonAsync<object, EmailCampaignResultDto>(
                    "api/retention/win-back-notify", new { });
                if (res != null)
                {
                    _notify?.Invoke(res.SummaryMessage, res.SmtpConfigured && res.SentCount > 0 ? ToastLevel.Success : ToastLevel.Info);
                }
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async Task RenderRetentionLineChartAsync()
        {
            if (_retentionLineChart == null) return;
            try
            {
                BiChartResponseDto chartData = null;
                DateTime start = _dtStart != null ? _dtStart.Value.Date : DateTime.Today.AddMonths(-6);
                DateTime end = _dtEnd != null ? _dtEnd.Value.Date : DateTime.Today;
                string period = (_cboPeriod != null && _cboPeriod.SelectedItem != null)
                    ? _cboPeriod.SelectedItem.ToString().ToLowerInvariant()
                    : "monthly";
                RoleDashboardResponseDto dash = await _biService.GetRoleDashboardAsync(start, end, null, period);

                if (dash != null && dash.Charts != null)
                {
                    DashboardChartItemDto retention = dash.Charts.FirstOrDefault(c =>
                        c.Data != null && !string.IsNullOrWhiteSpace(c.Data.Title) &&
                        c.Data.Title.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (retention != null && retention.Data != null && retention.Data.Points != null && retention.Data.Points.Count > 0)
                    {
                        chartData = new BiChartResponseDto
                        {
                            Title = "Customer Retention Trend",
                            Subtitle = "Tracks returning vs. one-time and at-risk customers to evaluate loyalty & discount retention impact.",
                            PrimarySeriesName = string.IsNullOrWhiteSpace(retention.Data.PrimarySeriesName) ? "Customers" : retention.Data.PrimarySeriesName,
                            SecondarySeriesName = retention.Data.SecondarySeriesName,
                            WhatItRepresents = retention.Data.WhatItRepresents,
                            CurrentAnalysis = retention.Data.CurrentAnalysis,
                            Observations = retention.Data.Observations != null ? new List<string>(retention.Data.Observations) : new List<string>(),
                            Recommendations = retention.Data.Recommendations != null ? new List<BiRecommendedActionDto>(retention.Data.Recommendations) : new List<BiRecommendedActionDto>(),
                            Points = retention.Data.Points
                        };
                    }
                }

                if (chartData == null && _latestSnapshot != null)
                {
                    chartData = new BiChartResponseDto
                    {
                        Title = "Customer Retention Overview",
                        Subtitle = "Breakdown of active, returning, one-time, and 90+ day at-risk customers to guide retention programs.",
                        PrimarySeriesName = "Customers",
                        Points = new List<ChartPointDto>
                        {
                            new ChartPointDto { Label = "Total Customers", Value = _latestSnapshot.TotalCustomersCount },
                            new ChartPointDto { Label = "Returning", Value = _latestSnapshot.ReturningCustomersCount },
                            new ChartPointDto { Label = "One-Time", Value = _latestSnapshot.OneTimeCustomersCount },
                            new ChartPointDto { Label = "At-Risk (90+ Days)", Value = _latestSnapshot.InactiveCustomers90DaysCount }
                        }
                    };
                }

                if (chartData != null)
                {
                    EnrichRetentionChartInsights(chartData);
                    _retentionLineChart.RenderChart(chartData, SeriesChartType.Line);
                    BiChartResponseDto captured = chartData;
                    _retentionLineChart.AttachInteractiveClick(
                        () => ShowRetentionChartDetailModal(captured),
                        (pt, idx) => ShowRetentionChartDetailModal(captured, pt));
                }
            }
            catch
            {
                // Resilient if chart endpoint fails
            }
        }

        private void EnrichRetentionChartInsights(BiChartResponseDto chart)
        {
            if (chart == null) return;

            if (string.IsNullOrWhiteSpace(chart.WhatItRepresents))
            {
                chart.WhatItRepresents =
                    "Measures how effectively your automotive repair shop retains customers over time by tracking returning customers, one-time visitors, and inactive (90+ day at-risk) accounts.";
            }

            if (string.IsNullOrWhiteSpace(chart.CurrentAnalysis))
            {
                if (_latestSnapshot != null)
                {
                    chart.CurrentAnalysis = string.Format(
                        "Current retention stands at {0:0.#}% ({1} returning vs. {2} one-time out of {3} total customers), with {4} customer(s) inactive for 90+ days.",
                        _latestSnapshot.ReturningCustomerRatePercent,
                        _latestSnapshot.ReturningCustomersCount,
                        _latestSnapshot.OneTimeCustomersCount,
                        _latestSnapshot.TotalCustomersCount,
                        _latestSnapshot.InactiveCustomers90DaysCount);
                }
                else
                {
                    chart.CurrentAnalysis = chart.Subtitle;
                }
            }

            if (chart.Observations == null || chart.Observations.Count == 0)
            {
                chart.Observations = new List<string>();
                if (_latestSnapshot != null)
                {
                    chart.Observations.Add(string.Format("Returning customers: {0} ({1:0.#}% return rate).",
                        _latestSnapshot.ReturningCustomersCount, _latestSnapshot.ReturningCustomerRatePercent));
                    chart.Observations.Add(string.Format("One-time customers eligible for follow-up offers: {0}.",
                        _latestSnapshot.OneTimeCustomersCount));
                    if (_latestSnapshot.InactiveCustomers90DaysCount > 0)
                        chart.Observations.Add(string.Format("{0} customer(s) have had no repair visit in 90+ days and are at risk of churning.",
                            _latestSnapshot.InactiveCustomers90DaysCount));
                }
            }

            if (chart.Recommendations == null || chart.Recommendations.Count == 0)
            {
                chart.Recommendations = new List<BiRecommendedActionDto>();
                if (_latestSnapshot != null && _latestSnapshot.InactiveCustomers90DaysCount > 0)
                {
                    chart.Recommendations.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Win-Back Promotion",
                        RecommendationTitle = "Re-engage At-Risk Customers (90+ Days)",
                        Rationale = string.Format("Launch a targeted win-back discount for {0} inactive customer(s) who have not visited in 90+ days.",
                            _latestSnapshot.InactiveCustomers90DaysCount),
                        BiBasis = "Customer Retention Rate",
                        BiFinding = chart.CurrentAnalysis,
                        ExpectedOutcome = "Bring inactive customers back for maintenance and improve returning customer rate.",
                        SuggestedName = "Win-Back 10% Off",
                        SuggestedPromoCode = "WINBACK10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m,
                        TargetCustomerSegment = "Inactive 90+ Days"
                    });
                }
                chart.Recommendations.Add(new BiRecommendedActionDto
                {
                    ActionKey = "LoyaltyBoost",
                    ButtonText = "Open Loyalty Programs",
                    RecommendationTitle = "Convert One-Time Customers with Loyalty Points",
                    Rationale = "Reward first-time customers with bonus loyalty points on their next PMS or repair visit to increase repeat visits."
                });
            }
        }

        private static bool IsCallerOwner
        {
            get
            {
                return UserSession.Roles != null &&
                       UserSession.Roles.Any(r => string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase));
            }
        }

        private static bool IsCallerManager
        {
            get
            {
                return UserSession.Roles != null &&
                       UserSession.Roles.Any(r => string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase));
            }
        }

        private void ShowRetentionChartDetailModal(BiChartResponseDto chart, ChartPointDto selectedPoint = null)
        {
            if (chart == null) return;
            var rows = new List<PlatformKpiDetailRowDto>();
            string primary = string.IsNullOrWhiteSpace(chart.PrimarySeriesName) ? "Customers" : chart.PrimarySeriesName;
            bool hasSecondary = !string.IsNullOrWhiteSpace(chart.SecondarySeriesName);
            string col4Header = hasSecondary ? chart.SecondarySeriesName : "Share (%)";

            foreach (ChartPointDto p in chart.Points ?? new List<ChartPointDto>())
            {
                string col4 = hasSecondary
                    ? p.SecondaryValue.ToString("N2")
                    : (p.Percentage > 0 ? p.Percentage.ToString("0.0") + "%" : "-");
                rows.Add(new PlatformKpiDetailRowDto
                {
                    Col1 = p.Label ?? "-",
                    Col2 = primary,
                    Col3 = p.Value.ToString("N0"),
                    Col4 = col4
                });
            }

            string pointHighlight = selectedPoint != null
                ? string.Format("{0}: {1:N0}{2}",
                    selectedPoint.Label,
                    selectedPoint.Value,
                    hasSecondary ? string.Format(" ({0}: {1:N0})", chart.SecondarySeriesName, selectedPoint.SecondaryValue) : string.Empty)
                : null;

            bool canCreatePromo = !UserSession.IsStarterPlan && (IsCallerOwner || IsCallerManager);

            BiRecommendedActionDto discountRec = null;
            if (chart.Recommendations != null)
            {
                discountRec = chart.Recommendations.FirstOrDefault(r =>
                    string.Equals(r.ActionKey, "CreateDiscount", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.ActionKey, "WinBack", StringComparison.OrdinalIgnoreCase));
            }

            Action onCreatePromo = canCreatePromo
                ? (Action)(() => OpenCreatePromotionModal(chart, discountRec, selectedPoint))
                : null;

            Action<BiRecommendedActionDto> onRecSelected = rec =>
            {
                if (rec == null) return;
                if ((string.Equals(rec.ActionKey, "CreateDiscount", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(rec.ActionKey, "WinBack", StringComparison.OrdinalIgnoreCase))
                    && canCreatePromo)
                {
                    OpenCreatePromotionModal(chart, rec, selectedPoint);
                }
                else if (string.Equals(rec.ActionKey, "LoyaltyBoost", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(rec.ActionKey, "CreateLoyalty", StringComparison.OrdinalIgnoreCase))
                {
                    if (tabControl != null) tabControl.SelectedTab = tabLoyalty;
                }
                else if (string.Equals(rec.ActionKey, "WinBack", StringComparison.OrdinalIgnoreCase))
                {
                    if (tabControl != null) tabControl.SelectedTab = tabCustomers;
                }
                else if (tabControl != null)
                {
                    tabControl.SelectedTab = tabDiscounts;
                }
            };

            using (var dlg = new DrilldownTableModal(
                (chart.Title ?? "Customer Retention") + " - Full Breakdown",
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
                ? "This promotion is backed by Retention Analytics and will be approved automatically."
                : "This promotion proposal will be sent to the Owner for approval.";

            string biBasis = rec != null && !string.IsNullOrWhiteSpace(rec.BiBasis)
                ? rec.BiBasis
                : "Customer Retention Rate";
            string finding = rec != null && !string.IsNullOrWhiteSpace(rec.BiFinding)
                ? rec.BiFinding
                : (!string.IsNullOrWhiteSpace(chart?.CurrentAnalysis) ? chart.CurrentAnalysis : (chart?.Subtitle ?? string.Empty));

            if (selectedPoint != null && !string.IsNullOrWhiteSpace(selectedPoint.Label))
            {
                string ptNote = string.Format("Selected chart point: {0} ({1:N0}).", selectedPoint.Label, selectedPoint.Value);
                finding = string.IsNullOrWhiteSpace(finding) ? ptNote : ptNote + " " + finding;
            }

            var prefill = new DiscountPromotionDto
            {
                PromoCode = rec != null && !string.IsNullOrWhiteSpace(rec.SuggestedPromoCode)
                    ? rec.SuggestedPromoCode
                    : "RET-" + DateTime.Now.ToString("MMdd"),
                Name = rec != null && !string.IsNullOrWhiteSpace(rec.SuggestedName)
                    ? rec.SuggestedName
                    : (selectedPoint != null ? selectedPoint.Label + " Retention Promo" : "Win-Back 10% Off"),
                DiscountValue = rec != null && rec.SuggestedDiscountValue >= 1m && rec.SuggestedDiscountValue <= 100m
                    ? rec.SuggestedDiscountValue
                    : 10m,
                MinimumSpend = rec != null ? rec.SuggestedMinimumSpend : null,
                EligibilityCriteria = rec != null && !string.IsNullOrWhiteSpace(rec.TargetCustomerSegment)
                    ? rec.TargetCustomerSegment
                    : "Inactive 90+ Days",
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
                    if (tabControl != null) tabControl.SelectedTab = tabDiscounts;
                    if (_discountsTabPage != null)
                        _ = _discountsTabPage.RefreshDataAsync();
                }
            }
        }

        private void AddMiniBiCard(string title, string value, string subtitle, Color accent, Action onClick)
        {
            var card = new Panel
            {
                Size = new Size(228, 82),
                BackColor = AppTheme.Surface,
                Margin = new Padding(0, 0, 12, 4),
                Cursor = Cursors.Hand
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using (var brush = new SolidBrush(accent)) e.Graphics.FillRectangle(brush, 0, 0, 4, card.Height);
            };

            card.Controls.Add(new Label { Text = title, ForeColor = AppTheme.SecondaryText, Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 8), Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = value, ForeColor = AppTheme.MainText, Font = new Font("Segoe UI", 13.5f, FontStyle.Bold), AutoSize = true, Location = new Point(11, 26), Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = subtitle + "  \u25B8", ForeColor = accent, Font = new Font("Segoe UI", 7.5f), AutoSize = true, Location = new Point(12, 58), Cursor = Cursors.Hand });

            EventHandler enter = (s, e) => card.BackColor = Color.FromArgb(245, 248, 255);
            EventHandler leave = (s, e) => card.BackColor = AppTheme.Surface;
            EventHandler click = (s, e) => onClick?.Invoke();

            card.MouseEnter += enter;
            card.MouseLeave += leave;
            card.Click += click;
            foreach (Control c in card.Controls)
            {
                c.MouseEnter += enter;
                c.MouseLeave += leave;
                c.Click += click;
            }

            flpBiStrip.Controls.Add(card);
        }

        private async Task OpenBiChartPopupAsync(string biBasis)
        {
            try
            {
                DateTime start = DateTime.Today.AddMonths(-6);
                DateTime end = DateTime.Today;
                RoleDashboardResponseDto dash = await _biService.GetRoleDashboardAsync(start, end, null, "monthly");
                DashboardChartItemDto matched = null;

                if (dash != null && dash.Charts != null && dash.Charts.Count > 0)
                {
                    string key = (biBasis ?? string.Empty).ToLowerInvariant();
                    matched = dash.Charts.FirstOrDefault(c =>
                        c.Data != null && !string.IsNullOrWhiteSpace(c.Data.Title) &&
                        ((key.Contains("sales") && c.Data.Title.IndexOf("Sales", StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (key.Contains("branch") && c.Data.Title.IndexOf("Branch", StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (key.Contains("feedback") && c.Data.Title.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (key.Contains("complaint") && c.Data.Title.IndexOf("Feedback", StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (key.Contains("repair") && c.Data.Title.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0) ||
                         (key.Contains("retention") && c.Data.Title.IndexOf("Retention", StringComparison.OrdinalIgnoreCase) >= 0)))
                        ?? dash.Charts[0];
                }

                using (var dlg = new BaseDialog(
                    "Live BI Insight - " + (matched != null && matched.Data != null ? matched.Data.Title : biBasis),
                    "Close",
                    "Live business intelligence chart for proposal verification.",
                    600,
                    440))
                {
                    var chartCard = new BiChartCard { Dock = DockStyle.Fill, Margin = new Padding(0) };
                    if (matched != null && matched.Data != null)
                    {
                        SeriesChartType ct = SeriesChartType.Column;
                        if (matched.ChartType == "Line") ct = SeriesChartType.Line;
                        else if (matched.ChartType == "Doughnut") ct = SeriesChartType.Pie;
                        else if (matched.ChartType == "Bar") ct = SeriesChartType.Bar;
                        chartCard.RenderChart(matched.Data, ct);
                    }
                    dlg.AddContent(chartCard);
                    dlg.ShowDialog(FindForm());
                }
            }
            catch
            {
                // Ignore if chart endpoint unavailable
            }
        }
    }

    /// <summary>
    /// Shared Owner Review Proposal dialog built on BaseDialog + FormField displaying Manager's BI
    /// justification side-by-side with the Live BI Snapshot + clickable View BI Chart button.
    /// </summary>
    internal sealed class OwnerProposalReviewModal : BaseDialog
    {
        private readonly Func<bool, string, Task> _onReview;
        private readonly TextBox _txtRemarks;
        private readonly FormField _remarksField;
        private readonly Button _btnReject;
        private bool _approveDecision = true;

        public OwnerProposalReviewModal(
            string title,
            string proposalDetails,
            string proposedBy,
            string biBasis,
            string biFinding,
            string expectedOutcome,
            RetentionBiSnapshotDto snapshot,
            Func<string, Task> openBiChart,
            Func<bool, string, Task> onReview)
            : base(
                title,
                "Approve & activate",
                "Verify the manager's justification against live BI metrics before approving or rejecting.",
                780,
                620)
        {
            _onReview = onReview;

            // Add destructive Reject button in footer beside Approve & Cancel
            _btnReject = CreateDialogButton("Reject proposal", isPrimary: false, isDestructive: true);
            _btnReject.Dock = DockStyle.Right;
            _btnReject.Width = 136;
            _btnReject.Click += async (s, e) => await TriggerRejectAsync();

            var rejectSpacer = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.Transparent, Tag = "NoTheme" };
            FooterPanel.Controls.Add(rejectSpacer);
            FooterPanel.Controls.Add(_btnReject);
            FooterPanel.Controls.SetChildIndex(_btnReject, 2);
            FooterPanel.Controls.SetChildIndex(rejectSpacer, 3);

            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));

            var left = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 0, 14, 0) };
            int ly = 4;
            ly = AddBlock(left, "PROPOSAL DETAILS", proposalDetails, ly, Theme.DialogTextPrimary);
            ly = AddBlock(left, "PROPOSED BY", string.IsNullOrWhiteSpace(proposedBy) ? "Manager" : proposedBy, ly, Theme.DialogTextSecondary);
            ly = AddBlock(left, "BI BASIS (KPI / GRAPH SOURCE)", string.IsNullOrWhiteSpace(biBasis) ? "-" : biBasis, ly, Theme.DialogPrimary);
            AddBlock(left, "REASON", string.IsNullOrWhiteSpace(biFinding) ? "No reason documented." : biFinding, ly, Theme.DialogTextPrimary);

            var right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.DialogInfoCardBg,
                Padding = new Padding(14, 12, 14, 12)
            };
            right.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.DialogInfoCardBorder))
                    e.Graphics.DrawRectangle(pen, 0, 0, right.Width - 1, right.Height - 1);
            };

            int ry = 10;
            right.Controls.Add(new Label
            {
                Text = "LIVE BI SNAPSHOT",
                Font = Theme.DialogSectionFont,
                ForeColor = Theme.DialogPrimary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(14, ry)
            });
            ry += 28;

            if (snapshot != null)
            {
                ry = AddSnapRow(right, "Returning Customer Rate", snapshot.ReturningCustomerRatePercent.ToString("0.0") + "%", ry);
                ry = AddSnapRow(right, "Returning vs One-Time", string.Format("{0} returning / {1} one-time", snapshot.ReturningCustomersCount, snapshot.OneTimeCustomersCount), ry);
                ry = AddSnapRow(right, "Inactive (90+ Days)", snapshot.InactiveCustomers90DaysCount + " customer(s)", ry);
                ry = AddSnapRow(right, "30-Day Sales Revenue", "\u20B1" + snapshot.Sales30Days.ToString("N2"), ry);
                ry = AddSnapRow(right, "Open Complaints", snapshot.OpenComplaintsCount.ToString(), ry);
                ry = AddSnapRow(right, "Average Rating", snapshot.AverageRating.ToString("0.0") + " \u2605", ry);
            }
            else
            {
                right.Controls.Add(new Label { Text = "Live BI snapshot unavailable.", ForeColor = Theme.DialogTextSecondary, BackColor = Color.Transparent, AutoSize = true, Location = new Point(14, ry) });
                ry += 28;
            }

            if (openBiChart != null)
            {
                var btnChart = CreateDialogButton("View live BI chart", isPrimary: false, isDestructive: false);
                btnChart.Size = new Size(160, 34);
                btnChart.Location = new Point(14, ry + 8);
                btnChart.Click += async (s, e) => await openBiChart(biBasis);
                right.Controls.Add(btnChart);
            }

            split.Controls.Add(left, 0, 0);
            split.Controls.Add(right, 1, 0);

            _txtRemarks = new TextBox();
            _txtRemarks.TextChanged += (s, e) => { MarkDirty(); _remarksField.ClearError(); };
            _remarksField = new FormField(
                "Owner decision remarks",
                _txtRemarks,
                required: false,
                placeholder: "Required if rejecting this proposal");
            _remarksField.Dock = DockStyle.Bottom;
            _remarksField.Margin = new Padding(0, 12, 0, 0);

            BodyPanel.AutoScroll = false;
            BodyPanel.Controls.Add(split);
            BodyPanel.Controls.Add(_remarksField);
            ClearDirty();
        }

        private async Task TriggerRejectAsync()
        {
            _approveDecision = false;
            string remarks = (_txtRemarks.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(remarks))
            {
                _remarksField.SetError("Enter a reason before rejecting this proposal.");
                _remarksField.FocusInput();
                _approveDecision = true;
                return;
            }

            _btnReject.Enabled = false;
            PrimaryButton.Enabled = false;
            try
            {
                await _onReview(false, remarks);
                ClearDirty();
                AllowCloseWithoutPrompt();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                ShowDialogError(Services.Errors.UserMessageService.FormatUserMessage(ex));
                _btnReject.Enabled = true;
                PrimaryButton.Enabled = true;
                _approveDecision = true;
            }
        }

        protected override async Task<bool> OnSubmitAsync()
        {
            string remarks = (_txtRemarks.Text ?? string.Empty).Trim();
            await _onReview(_approveDecision, remarks);
            return true;
        }

        private static int AddBlock(Panel parent, string label, string content, int y, Color valueColor)
        {
            parent.Controls.Add(new Label
            {
                Text = label,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                AutoSize = true,
                Location = new Point(2, y)
            });
            var lblVal = new Label
            {
                Text = content,
                Font = Theme.DialogInputFont,
                ForeColor = valueColor,
                AutoSize = true,
                MaximumSize = new Size(375, 0),
                Location = new Point(2, y + 18)
            };
            parent.Controls.Add(lblVal);
            return y + 26 + lblVal.PreferredHeight + 10;
        }

        private static int AddSnapRow(Panel parent, string label, string value, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = label,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(14, y)
            });
            parent.Controls.Add(new Label
            {
                Text = value,
                Font = Theme.DialogLabelFont,
                ForeColor = Theme.DialogTextPrimary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(14, y + 17)
            });
            return y + 44;
        }
    }

    /// <summary>
    /// Customers tab inside Retention with consistent pagination: view customer loyalty balances,
    /// award points with a required reason, and redeem points directly onto an active repair job.
    /// </summary>
    internal sealed class CustomerLoyaltyTabPage : BaseModulePage
    {
        private const int PageSize = 15;
        private readonly ApiClient _apiClient;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;

        private TextBox _txtSearch;
        private DataGridView _grid;
        private Label _lblCount;
        private Label _lblPageInfo;
        private Button _btnPrev;
        private Button _btnNext;

        private List<CustomerLoyaltyBalanceDto> _allBalances = new List<CustomerLoyaltyBalanceDto>();
        private List<CustomerLoyaltyBalanceDto> _pageBalances = new List<CustomerLoyaltyBalanceDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;

        public CustomerLoyaltyTabPage(ApiClient apiClient, Action<string, ToastLevel> notify)
            : base(
                "Customer Loyalty Points",
                "Apply loyalty points with a documented reason or redeem points directly onto an active repair job.")
        {
            _apiClient = apiClient;
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            BuildUi();
        }

        private void BuildUi()
        {
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = AppTheme.Surface,
                Padding = new Padding(12, 9, 12, 8),
                WrapContents = false
            };

            _txtSearch = new TextBox { Width = 220, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 3, 8, 0) };
            _txtSearch.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); }
            };

            var btnSearch = MakeBtn("Search", 74, AppTheme.Surface, AppTheme.MainText);
            btnSearch.Click += async (s, e) => { _currentPage = 1; await RefreshDataAsync(); };

            var btnAward = MakeBtn("+ Apply Loyalty Points", 162, AppTheme.Primary, Color.White);
            btnAward.FlatAppearance.BorderSize = 0;
            btnAward.Click += async (s, e) => await HandleAwardPointsAsync();

            var btnRedeem = MakeBtn("Redeem to Repair Job", 162, AppTheme.Success, Color.White);
            btnRedeem.FlatAppearance.BorderSize = 0;
            btnRedeem.Click += async (s, e) => await HandleRedeemPointsAsync();

            var btnRefresh = MakeBtn("Refresh", 78, AppTheme.Surface, AppTheme.MainText);
            btnRefresh.Click += async (s, e) => await RefreshDataAsync();

            toolbar.Controls.Add(_txtSearch);
            toolbar.Controls.Add(btnSearch);
            toolbar.Controls.Add(btnAward);
            toolbar.Controls.Add(btnRedeem);
            toolbar.Controls.Add(btnRefresh);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = AppTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                RowTemplate = { Height = 34 },
                ColumnHeadersHeight = 36
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Customer", DataPropertyName = "CustomerName", FillWeight = 150 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Return Visits", DataPropertyName = "ReturnIndicator", FillWeight = 80 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loyalty Program", DataPropertyName = "ProgramName", FillWeight = 135 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Current Points", DataPropertyName = "PointsBalance", FillWeight = 85 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total Earned", DataPropertyName = "LifetimePointsEarned", FillWeight = 80 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total Redeemed", DataPropertyName = "LifetimePointsRedeemed", FillWeight = 85 });

            var paginationPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 8, 14, 8)
            };
            paginationPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, paginationPanel.Width - 1, paginationPanel.Height - 1);
            };

            _lblCount = new Label { Text = "Showing 0 of 0", ForeColor = AppTheme.SecondaryText, Dock = DockStyle.Left, Width = 240, TextAlign = ContentAlignment.MiddleLeft };

            var pagerFlow = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, BackColor = AppTheme.Surface };
            _btnPrev = MakeBtn("Previous", 80, AppTheme.Surface, AppTheme.MainText);
            _btnPrev.Click += (s, e) => { if (_currentPage > 1) { _currentPage--; BindPage(); } };
            _lblPageInfo = new Label { Text = "Page 1 of 1", ForeColor = AppTheme.MainText, AutoSize = true, Margin = new Padding(8, 6, 8, 0) };
            _btnNext = MakeBtn("Next", 72, AppTheme.Surface, AppTheme.MainText);
            _btnNext.Click += (s, e) => { if (_currentPage < _totalPages) { _currentPage++; BindPage(); } };

            pagerFlow.Controls.Add(_btnPrev);
            pagerFlow.Controls.Add(_lblPageInfo);
            pagerFlow.Controls.Add(_btnNext);
            paginationPanel.Controls.Add(pagerFlow);
            paginationPanel.Controls.Add(_lblCount);

            BodyPanel.Controls.Add(_grid);
            BodyPanel.Controls.Add(toolbar);
            BodyPanel.Controls.Add(paginationPanel);
        }

        private void BindPage()
        {
            _totalPages = Math.Max(1, (int)Math.Ceiling(_allBalances.Count / (double)PageSize));
            if (_currentPage > _totalPages) _currentPage = _totalPages;

            _pageBalances = _allBalances.Skip((_currentPage - 1) * PageSize).Take(PageSize).ToList();
            _grid.DataSource = null;
            _grid.DataSource = _pageBalances;

            int start = _allBalances.Count == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
            int end = Math.Min(_currentPage * PageSize, _allBalances.Count);
            _lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _allBalances.Count);
            _lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
            _btnPrev.Enabled = _currentPage > 1;
            _btnNext.Enabled = _currentPage < _totalPages;
        }

        private CustomerLoyaltyBalanceDto GetSelectedBalance()
        {
            if (_grid.SelectedRows.Count == 0) return null;
            int idx = _grid.SelectedRows[0].Index;
            if (idx < 0 || idx >= _pageBalances.Count) return null;
            return _pageBalances[idx];
        }

        protected override async Task LoadDataAsync()
        {
            string search = (_txtSearch.Text ?? string.Empty).Trim();
            string url = string.IsNullOrEmpty(search)
                ? "api/loyalty/balances"
                : "api/loyalty/balances?search=" + Uri.EscapeDataString(search);

            _allBalances = await _apiClient.GetJsonAsync<List<CustomerLoyaltyBalanceDto>>(url) ?? new List<CustomerLoyaltyBalanceDto>();
            BindPage();
        }

        private async Task<List<LookupItem>> GetProgramsLookupAsync()
        {
            PagedResultDto<LoyaltyProgramDto> page = await _apiClient.GetJsonAsync<PagedResultDto<LoyaltyProgramDto>>(
                "api/loyalty/programs?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<LoyaltyProgramDto>())
                .Where(p => p.IsActive && !p.IsDeleted && string.Equals(p.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase))
                .Select(p => new LookupItem { Value = p.Id.ToString(), Label = p.Name })
                .ToList();
        }

        private async Task HandleAwardPointsAsync()
        {
            List<LookupItem> customers = await _lookups.GetCustomersAsync();
            List<LookupItem> programs = await GetProgramsLookupAsync();
            if (customers.Count == 0 || programs.Count == 0)
            {
                _notify?.Invoke("Ensure at least one customer and one active, approved loyalty program exist first.", ToastLevel.Warning);
                return;
            }

            CustomerLoyaltyBalanceDto sel = GetSelectedBalance();
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "CustomerId", Label = "Customer", LookupOptions = customers, InitialValue = sel != null ? sel.CustomerId.ToString() : string.Empty, Required = true },
                new ModalFieldSpec { Key = "LoyaltyProgramId", Label = "Loyalty Program", LookupOptions = programs, InitialValue = sel != null ? sel.LoyaltyProgramId.ToString() : programs[0].Value, Required = true },
                new ModalFieldSpec { Key = "Points", Label = "Points to Apply", InitialValue = "100", Required = true },
                new ModalFieldSpec { Key = "Remarks", Label = "Reason for Applying Points", Required = true, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Apply Loyalty Points to Customer", "Apply Points", fields, async v =>
            {
                var res = await _apiClient.PostJsonAsync<object, Dictionary<string, object>>("api/loyalty/award", new
                {
                    CustomerId = int.Parse(v["CustomerId"]),
                    LoyaltyProgramId = int.Parse(v["LoyaltyProgramId"]),
                    Points = int.Parse(v["Points"]),
                    Remarks = v["Remarks"]
                });
                object bal = null;
                if (res != null) res.TryGetValue("pointsBalance", out bal);
                _notify?.Invoke(string.Format("Loyalty points applied! Updated balance: {0} pts.", bal ?? "updated"), ToastLevel.Success);
            }, 520, 440))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    await RefreshDataAsync();
                }
            }
        }

        private async Task HandleRedeemPointsAsync()
        {
            CustomerLoyaltyBalanceDto sel = GetSelectedBalance();
            if (sel == null)
            {
                _notify?.Invoke("Please select a customer row with loyalty points first.", ToastLevel.Warning);
                return;
            }

            PagedResultDto<RepairJobDto> jobsPage = await _apiClient.GetJsonAsync<PagedResultDto<RepairJobDto>>(
                "api/repair-jobs?pageNumber=1&pageSize=200");
            List<LookupItem> activeJobs = (jobsPage?.Items ?? new List<RepairJobDto>())
                .Where(j => j.CustomerId == sel.CustomerId &&
                            !j.IsDeleted &&
                            !string.Equals(j.Status, "Completed", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(j.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .Select(j => new LookupItem
                {
                    Value = j.Id.ToString(),
                    Label = string.Format("{0} - {1} (\u20B1{2:N2}, {3})", j.JobNumber, j.PlateNumber ?? "Vehicle", j.TotalCost, j.Status)
                })
                .ToList();

            if (activeJobs.Count == 0)
            {
                _notify?.Invoke(sel.CustomerName + " has no active repair job to apply redeemed loyalty points to.", ToastLevel.Warning);
                return;
            }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "RepairJobId", Label = "Customer's Active Repair Job", LookupOptions = activeJobs, Required = true },
                new ModalFieldSpec { Key = "Points", Label = string.Format("Points to Redeem (Available: {0} pts)", sel.PointsBalance), InitialValue = Math.Min(100, sel.PointsBalance).ToString(), Required = true },
                new ModalFieldSpec { Key = "Remarks", Label = "Redemption Notes (Optional)", IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Redeem Points - " + sel.CustomerName, "Redeem to Job", fields, async v =>
            {
                var res = await _apiClient.PostJsonAsync<object, Dictionary<string, object>>("api/loyalty/redeem", new
                {
                    CustomerId = sel.CustomerId,
                    LoyaltyProgramId = sel.LoyaltyProgramId,
                    RepairJobId = int.Parse(v["RepairJobId"]),
                    Points = int.Parse(v["Points"]),
                    Remarks = v["Remarks"]
                });
                object bal = null;
                if (res != null) res.TryGetValue("pointsBalance", out bal);
                _notify?.Invoke(string.Format("Points redeemed and deducted from repair job! Remaining balance: {0} pts.", bal ?? "updated"), ToastLevel.Success);
            }, 540, 400))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    await RefreshDataAsync();
                }
            }
        }

        private static Button MakeBtn(string text, int width, Color bg, Color fg)
        {
            var b = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Font = AppTheme.ButtonFont,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            b.FlatAppearance.BorderColor = AppTheme.Border;
            return b;
        }
    }

    public sealed class DiscountPromotionModal : BaseDialog
    {
        private readonly Func<object, Task> _onSave;
        private readonly FormValidator _validator = new FormValidator();

        private readonly TextBox _txtCode;
        private readonly TextBox _txtName;
        private readonly NumericUpDown _numPercent;
        private readonly NumericUpDown _numMinSpend;
        private readonly ComboBox _cboEligibility;
        private readonly DateTimePicker _dtValidFrom;
        private readonly DateTimePicker _dtValidUntil;
        private readonly CheckBox _chkNoExpiry;
        private readonly ComboBox _cboBiBasis;
        private readonly TextBox _txtReason;

        public DiscountPromotionModal(
            string title,
            string saveText,
            string infoBannerText,
            DiscountPromotionDto existing,
            Func<object, Task> onSave,
            bool isEdit = true)
            : base(title, saveText, infoBannerText, 600, 760)
        {
            _onSave = onSave;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int r = 0;

            // --- Section 1: Promotion ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Promotion", topMargin: 0), 0, r++);

            var promoGrid = CreateTwoColumnGrid();
            _txtCode = new TextBox { Text = existing != null ? (existing.PromoCode ?? string.Empty) : "PROMO-" + DateTime.Now.ToString("MMdd") };
            _txtCode.TextChanged += (s, e) => MarkDirty();
            var codeField = _validator.Register(
                new FormField("Promo code", _txtCode, required: true, placeholder: "e.g. PROMO-1217"),
                () => string.IsNullOrWhiteSpace((_txtCode.Text ?? string.Empty).Trim()) ? "Enter a promo code." : null);
            codeField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            _txtName = new TextBox { Text = existing != null ? (existing.Name ?? string.Empty) : string.Empty };
            _txtName.TextChanged += (s, e) => MarkDirty();
            var nameField = _validator.Register(
                new FormField("Promotion name", _txtName, required: true, placeholder: "e.g. Returning Customer 10% Off"),
                () => string.IsNullOrWhiteSpace((_txtName.Text ?? string.Empty).Trim()) ? "Enter a promotion name." : null);
            nameField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

            promoGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            promoGrid.Controls.Add(codeField, 0, 0);
            promoGrid.Controls.Add(nameField, 1, 0);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(promoGrid, 0, r++);

            // --- Section 2: Discount rules ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Discount rules", topMargin: 4), 0, r++);

            var rulesGrid = CreateTwoColumnGrid();
            _numPercent = new NumericUpDown
            {
                DecimalPlaces = 0,
                Minimum = 1,
                Maximum = 100,
                Increment = 5,
                Value = existing != null && existing.DiscountValue >= 1m && existing.DiscountValue <= 100m ? existing.DiscountValue : 10m
            };
            _numPercent.ValueChanged += (s, e) => MarkDirty();
            var pctField = _validator.Register(
                new FormField("Discount percentage (%)", _numPercent, required: true, helperText: "Fixed percentage discount (1% to 100%)."),
                () => (_numPercent.Value <= 0m || _numPercent.Value > 100m) ? "Percentage must be between 1 and 100." : null);
            pctField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            _numMinSpend = new NumericUpDown
            {
                DecimalPlaces = 2,
                Minimum = 0m,
                Maximum = 1000000m,
                Increment = 100m,
                Value = existing != null && existing.MinimumSpend.HasValue && existing.MinimumSpend.Value >= 0m ? existing.MinimumSpend.Value : 0m
            };
            _numMinSpend.ValueChanged += (s, e) => MarkDirty();
            var minField = new FormField("Minimum spend (\u20B1)", _numMinSpend, required: false, helperText: "Leave 0 for no minimum spend.");
            minField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

            rulesGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rulesGrid.Controls.Add(pctField, 0, 0);
            rulesGrid.Controls.Add(minField, 1, 0);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(rulesGrid, 0, r++);

            _cboEligibility = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
            _cboEligibility.Items.AddRange(new object[]
            {
                "All Customers",
                "Returning Customers (3+ Repairs)",
                "Inactive Customers (90+ Days)",
                "First-Time Customers",
                "Loyalty Members"
            });
            _cboEligibility.Text = existing != null ? existing.EligibilityCriteria : "Returning Customers (3+ Repairs)";
            _cboEligibility.TextChanged += (s, e) => MarkDirty();
            var eligField = _validator.Register(
                new FormField("Eligibility criteria", _cboEligibility, required: true),
                () => string.IsNullOrWhiteSpace((_cboEligibility.Text ?? string.Empty).Trim()) ? "Specify who qualifies for this discount." : null);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(eligField, 0, r++);

            // --- Section 3: Validity ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Validity", topMargin: 4), 0, r++);

            var validityGrid = CreateTwoColumnGrid();
            _dtValidFrom = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM dd, yyyy",
                Value = existing != null && existing.ValidFrom > DateTime.MinValue ? existing.ValidFrom : DateTime.Today
            };
            _dtValidFrom.ValueChanged += (s, e) => MarkDirty();
            var fromField = new FormField("Valid from", _dtValidFrom, required: true);
            fromField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            _dtValidUntil = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM dd, yyyy",
                Value = (existing != null && existing.ValidUntil.HasValue) ? existing.ValidUntil.Value : DateTime.Today.AddMonths(2)
            };
            _dtValidUntil.ValueChanged += (s, e) => MarkDirty();

            _chkNoExpiry = new CheckBox
            {
                Text = "No expiry",
                AccessibleName = "No expiry",
                AutoSize = true,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                Checked = isEdit && existing != null && !existing.ValidUntil.HasValue
            };
            _dtValidUntil.Enabled = !_chkNoExpiry.Checked;

            var untilField = _validator.Register(
                new FormField("Valid until", _dtValidUntil, required: false, extraBelowInput: _chkNoExpiry),
                () => (!_chkNoExpiry.Checked && _dtValidUntil.Value.Date < _dtValidFrom.Value.Date)
                    ? "Valid until cannot be earlier than Valid from."
                    : null);
            untilField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

            _chkNoExpiry.CheckedChanged += (s, e) =>
            {
                MarkDirty();
                _dtValidUntil.Enabled = !_chkNoExpiry.Checked;
                if (_chkNoExpiry.Checked) untilField.ClearError();
            };

            validityGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            validityGrid.Controls.Add(fromField, 0, 0);
            validityGrid.Controls.Add(untilField, 1, 0);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(validityGrid, 0, r++);

            // --- Section 4: Approval details ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Approval details", topMargin: 4), 0, r++);

            _cboBiBasis = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboBiBasis.Items.AddRange(new object[]
            {
                "Customer Retention Rate",
                "Sales Performance (Revenue Trend)",
                "Branch Performance",
                "Customer Feedback & Complaints",
                "Repair Volume & Workload"
            });
            if (existing != null && !string.IsNullOrWhiteSpace(existing.BiBasis) && _cboBiBasis.Items.Contains(existing.BiBasis))
                _cboBiBasis.SelectedItem = existing.BiBasis;
            else
                _cboBiBasis.SelectedIndex = 0;
            _cboBiBasis.SelectedIndexChanged += (s, e) => MarkDirty();
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(new FormField("BI basis (KPI / graph source)", _cboBiBasis, required: true), 0, r++);

            _txtReason = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                Text = existing != null ? (existing.BiFinding ?? string.Empty) : string.Empty
            };
            _txtReason.TextChanged += (s, e) => MarkDirty();
            var reasonField = _validator.Register(
                new FormField("Reason", _txtReason, required: true, placeholder: "Why is this promotion being created?", inputHeight: 84),
                () => string.IsNullOrWhiteSpace((_txtReason.Text ?? string.Empty).Trim())
                    ? "Enter a reason for creating this promotion."
                    : null);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(reasonField, 0, r++);

            BodyPanel.Controls.Add(root);
            ClearDirty();
            Shown += (s, e) => _txtName.Focus();
        }

        private static TableLayoutPanel CreateTwoColumnGrid()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            return grid;
        }

        protected override async Task<bool> OnSubmitAsync()
        {
            if (!_validator.ValidateAll())
            {
                return false;
            }

            decimal? minSpend = _numMinSpend.Value > 0m ? _numMinSpend.Value : (decimal?)null;

            await _onSave(new
            {
                PromoCode = _txtCode.Text.Trim(),
                Name = _txtName.Text.Trim(),
                Description = (string)null,
                DiscountType = "Percentage",
                DiscountValue = _numPercent.Value,
                MinimumSpend = minSpend,
                EligibilityCriteria = _cboEligibility.Text.Trim(),
                ValidFrom = _dtValidFrom.Value.Date.ToString("yyyy-MM-dd"),
                ValidUntil = _chkNoExpiry.Checked ? null : _dtValidUntil.Value.Date.ToString("yyyy-MM-dd"),
                BiBasis = _cboBiBasis.SelectedItem != null ? _cboBiBasis.SelectedItem.ToString() : "Customer Retention Rate",
                BiFinding = _txtReason.Text.Trim(),
                ExpectedOutcome = (string)null,
                IsActive = true
            });
            return true;
        }
    }

    internal sealed class DiscountManagementTabPage : CrudPageBase<DiscountPromotionDto>
    {
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<DiscountPromotionDto> _service;
        private readonly Button _btnReview;
        private readonly Button _btnNotifyEligible;
        private readonly Func<Task<RetentionBiSnapshotDto>> _getBiSnapshot;
        private readonly Func<string, Task> _openBiChart;

        private static bool IsCallerOwner
        {
            get
            {
                return UserSession.Roles != null &&
                       UserSession.Roles.Any(r => string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase));
            }
        }

        public DiscountManagementTabPage(
            ApiClient apiClient,
            Action<string, ToastLevel> notify,
            Func<Task<RetentionBiSnapshotDto>> getBiSnapshot = null,
            Func<string, Task> openBiChart = null)
            : base(
                "Discount & Promotion Management",
                "Review, edit, and manage BI-backed percentage promotions created from Business Intelligence charts. Staff apply approved promos directly in Repair Jobs.",
                "Promotion",
                "Archived promotions retain their usage count and audit history.",
                notify)
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<DiscountPromotionDto>(apiClient, "api/retention/discounts");
            _getBiSnapshot = getBiSnapshot;
            _openBiChart = openBiChart;

            AddButton.Visible = false;
            AddButton.Enabled = false;

            if (IsCallerOwner)
            {
                _btnReview = CreateSecondaryButton("Review Proposal", 132);
                _btnReview.ForeColor = AppTheme.Primary;
                _btnReview.Click += async (s, e) => await HandleReviewProposalAsync();
                RowActionsFlowPanel.Controls.Add(_btnReview);
            }

            _btnNotifyEligible = CreateSecondaryButton("Notify Eligible Customers", 184);
            _btnNotifyEligible.ForeColor = AppTheme.Primary;
            _btnNotifyEligible.Click += async (s, e) => await HandleNotifyEligibleCustomersAsync();
            RowActionsFlowPanel.Controls.Add(_btnNotifyEligible);

            UpdateActionButtons();
        }

        protected override void UpdateActionButtons()
        {
            base.UpdateActionButtons();
            AddButton.Visible = false;
            AddButton.Enabled = false;
            if (_btnReview != null)
            {
                bool isPending = SelectedItem != null &&
                                 !SelectedItem.IsDeleted &&
                                 string.Equals(SelectedItem.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase);
                _btnReview.Visible = IsCallerOwner && isPending;
                _btnReview.Enabled = IsCallerOwner && isPending;
            }
            if (_btnNotifyEligible != null)
            {
                bool isApprovedActive = SelectedItem != null &&
                                        !SelectedItem.IsDeleted &&
                                        SelectedItem.IsActive &&
                                        string.Equals(SelectedItem.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase);
                _btnNotifyEligible.Enabled = isApprovedActive;
            }
        }

        private async Task HandleNotifyEligibleCustomersAsync()
        {
            if (SelectedItem == null || SelectedItem.IsDeleted) return;
            DialogResult confirm = MessageBox.Show(
                FindForm(),
                string.Format(
                    "Email all eligible customers about \"{0}\" ({1}, Code: {2}) with its validity dates?",
                    SelectedItem.Name,
                    SelectedItem.DiscountDisplay,
                    SelectedItem.PromoCode),
                "Notify Eligible Customers",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                EmailCampaignResultDto res = await _apiClient.PostJsonAsync<object, EmailCampaignResultDto>(
                    "api/retention/discounts/" + SelectedItem.Id + "/notify-eligible", new { });
                if (res != null)
                {
                    Notify?.Invoke(res.SummaryMessage, res.SmtpConfigured && res.SentCount > 0 ? ToastLevel.Success : ToastLevel.Info);
                }
            }
            catch (Exception ex)
            {
                Notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        protected override void OnClearFilters()
        {
        }

        protected override void ConfigureGridColumns(DataGridView grid)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Code", DataPropertyName = "PromoCode", FillWeight = 78 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Promotion Name", DataPropertyName = "Name", FillWeight = 135 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Discount", DataPropertyName = "DiscountDisplay", FillWeight = 65 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Eligibility", DataPropertyName = "EligibilityCriteria", FillWeight = 130 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Created", DataPropertyName = "CreatedDateDisplay", FillWeight = 100 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Expires", DataPropertyName = "ValidUntilDisplay", FillWeight = 100 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Used", DataPropertyName = "TimesApplied", FillWeight = 45 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "StatusDisplay", FillWeight = 92 });
        }

        protected override Task<PagedResultDto<DiscountPromotionDto>> FetchPageAsync(int pageNumber, int pageSize, string search, bool includeArchived)
        {
            return _service.GetPagedAsync(pageNumber, pageSize, search, includeArchived, null);
        }

        private async Task HandleReviewProposalAsync()
        {
            if (!IsCallerOwner || SelectedItem == null) return;
            if (!string.Equals(SelectedItem.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)) return;

            RetentionBiSnapshotDto snap = _getBiSnapshot != null ? await _getBiSnapshot() : null;
            string detailsSummary = string.Format(
                "Promo: {0} ({1})\r\nDiscount: {2}  |  Eligibility: {3}\r\nValidity: {4:MMMM dd, yyyy} to {5}",
                SelectedItem.Name,
                SelectedItem.PromoCode,
                SelectedItem.DiscountDisplay,
                SelectedItem.EligibilityCriteria,
                SelectedItem.ValidFrom,
                SelectedItem.ValidUntilDisplay);

            using (var modal = new OwnerProposalReviewModal(
                "Review Discount Promotion Proposal",
                detailsSummary,
                SelectedItem.ProposedByName,
                SelectedItem.BiBasis,
                SelectedItem.BiFinding,
                SelectedItem.ExpectedOutcome,
                snap,
                _openBiChart,
                async (approve, remarks) =>
                {
                    await _apiClient.PostJsonAsync<object, DiscountPromotionDto>(
                        "api/retention/discounts/" + SelectedItem.Id + "/review",
                        new { Approve = approve, Remarks = remarks });
                }))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    Notify?.Invoke("Discount promotion proposal reviewed.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        protected override Task<bool> OnAddClickedAsync()
        {
            string title = IsCallerOwner ? "Create Discount Promotion" : "Propose Discount Promotion";
            string saveBtn = IsCallerOwner ? "Create" : "Submit proposal";
            string infoBanner = IsCallerOwner
                ? "This promotion will be approved automatically."
                : "This proposal will be sent to the Owner for approval.";

            using (var modal = new DiscountPromotionModal(title, saveBtn, infoBanner, null, async payload =>
            {
                await _service.CreateAsync(payload);
            }))
            {
                return Task.FromResult(modal.ShowDialog(FindForm()) == DialogResult.OK);
            }
        }

        protected override Task<bool> OnEditClickedAsync(DiscountPromotionDto item)
        {
            using (var modal = new DiscountPromotionModal("Edit Discount Promotion", "Save changes", null, item, async payload =>
            {
                await _service.UpdateAsync(item.Id, payload);
            }))
            {
                return Task.FromResult(modal.ShowDialog(FindForm()) == DialogResult.OK);
            }
        }

        protected override Task OnSoftDeleteConfirmedAsync(DiscountPromotionDto item) => _service.SoftDeleteAsync(item.Id);
        protected override Task OnRestoreClickedAsync(DiscountPromotionDto item) => _service.RestoreAsync(item.Id);
        protected override bool IsRowArchived(DiscountPromotionDto item) => item.IsDeleted;
        protected override string GetRowDisplayName(DiscountPromotionDto item) => item.PromoCode + " - " + item.Name;
    }
}
