using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Subscription
{
    public partial class MySubscriptionPage : UserControl, IModuleView
    {
        private readonly ApiClient _apiClient;
        private readonly Action<string, ToastLevel> _notify;
        private bool _isLoading;

        public MySubscriptionPage()
        {
            InitializeComponent();
            DoubleBuffered = true;
        }

        public MySubscriptionPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _notify = notify;
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null || _isLoading) return;
            _isLoading = true;
            try
            {
                TenantSubscriptionInfoDto info = await _apiClient.GetJsonAsync<TenantSubscriptionInfoDto>("api/tenant/subscription");
                if (info == null) return;

                flpCards.Controls.Clear();
                Color statusAccent = string.Equals(info.Status, "Active", StringComparison.OrdinalIgnoreCase)
                    ? Theme.Success
                    : (string.Equals(info.Status, "Trial", StringComparison.OrdinalIgnoreCase) ? Theme.TealDeep : Theme.Danger);

                AddSummaryCard("Current Plan", info.PlanName, info.BillingPeriod + "  \u2022  \u20B1" + info.PriceAmount.ToString("N2"), Theme.TealDeep);
                AddSummaryCard("Subscription Status", info.Status, string.Format("{0} day(s) remaining", info.DaysRemaining), statusAccent);
                AddSummaryCard("Validity Period", info.EndDate.ToString("MMMM dd, yyyy"), "Started " + info.StartDate.ToString("MMMM dd, yyyy"), Theme.SlateBlue);

                string branchLimit = info.MaxBranches >= 999 ? "Unlimited" : info.MaxBranches.ToString();
                string userLimit = info.MaxUsers >= 500 ? "Unlimited" : info.MaxUsers.ToString();
                AddSummaryCard("Usage & Quotas",
                    string.Format("{0}/{1} Branches", info.ActiveBranches, branchLimit),
                    string.Format("{0}/{1} Active Users", info.ActiveUsers, userLimit),
                    Theme.Navy);

                flpFeatures.Controls.Clear();
                foreach (string feat in info.IncludedFeatures ?? new List<string>())
                {
                    bool isExcluded = feat.StartsWith("No ", StringComparison.OrdinalIgnoreCase);
                    var lbl = new Label
                    {
                        AutoSize = true,
                        Font = Theme.BodyFont,
                        ForeColor = isExcluded ? Theme.TextSecondary : Theme.Navy,
                        Text = (isExcluded ? "\u2717  " : "\u2713  ") + feat,
                        Margin = new Padding(0, 3, 28, 3)
                    };
                    flpFeatures.Controls.Add(lbl);
                }

                dgvPayments.DataSource = null;
                dgvPayments.DataSource = info.RecentPayments ?? new List<TenantSubscriptionPaymentItemDto>();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
            finally { _isLoading = false; }
        }

        private void AddSummaryCard(string title, string value, string subtitle, Color accent)
        {
            var card = new Panel
            {
                Size = new Size(228, 108),
                BackColor = Theme.Surface,
                Margin = new Padding(0, 0, 14, 10),
                Padding = new Padding(14, 12, 12, 10)
            };
            card.Paint += (s, e) =>
            {
                using (var border = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
                using (var bar = new SolidBrush(accent))
                    e.Graphics.FillRectangle(bar, 0, 0, 4, card.Height);
            };

            var lblT = new Label { Text = title, AutoSize = true, Location = new Point(14, 12), Font = Theme.CaptionBoldFont, ForeColor = Theme.TextSecondary };
            var lblV = new Label { Text = value, AutoSize = true, Location = new Point(14, 34), Font = new Font("Segoe UI Semibold", 13.5f, FontStyle.Bold), ForeColor = Theme.Navy };
            var lblS = new Label { Text = subtitle, AutoSize = true, Location = new Point(14, 72), Font = Theme.CaptionFont, ForeColor = accent };

            card.Controls.Add(lblT);
            card.Controls.Add(lblV);
            card.Controls.Add(lblS);
            flpCards.Controls.Add(card);
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private void dgvPayments_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToLocalTime().ToString("MMMM dd, yyyy");
                e.FormattingApplied = true;
            }
            else if (e.Value is decimal dec)
            {
                e.Value = string.Format("\u20B1{0:N2}", dec);
                e.FormattingApplied = true;
            }
        }
    }
}
