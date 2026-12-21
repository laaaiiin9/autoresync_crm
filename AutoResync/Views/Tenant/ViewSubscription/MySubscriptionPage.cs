using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private Panel _pnlHero;
        private Panel _pnlQuotas;
        private TableLayoutPanel _tblFeatures;

        public MySubscriptionPage()
        {
            InitializeComponent();
            DoubleBuffered = true;
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
            {
                BuildModernLayout();
            }
        }

        public MySubscriptionPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _notify = notify;
        }

        private void BuildModernLayout()
        {
            Color pageBg = Color.FromArgb(245, 247, 250);
            BackColor = pageBg;
            pnlHeader.BackColor = pageBg;
            lblTitle.ForeColor = Theme.Navy;
            lblSubtitle.ForeColor = Theme.TextSecondary;
            ThemeManager.StyleButton(btnRefresh);

            pnlScrollHost.Controls.Clear();
            pnlScrollHost.BackColor = pageBg;
            pnlScrollHost.Padding = new Padding(0, 8, 8, 20);

            _pnlHero = new Panel
            {
                Dock = DockStyle.Top,
                Height = 148,
                BackColor = Color.FromArgb(21, 25, 43),
                Padding = new Padding(24, 18, 24, 18)
            };

            _pnlQuotas = CreateCardPanel(136);
            pnlFeaturesCard.Padding = new Padding(20, 16, 20, 18);
            pnlFeaturesCard.BackColor = Theme.Surface;
            pnlFeaturesCard.Height = 200;
            pnlFeaturesCard.Paint += PaintCardBorder;
            lblFeaturesTitle.ForeColor = Theme.Navy;

            pnlFeaturesCard.Controls.Remove(flpFeatures);
            _tblFeatures = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };
            _tblFeatures.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _tblFeatures.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlFeaturesCard.Controls.Add(_tblFeatures);
            _tblFeatures.BringToFront();

            pnlPaymentsCard.Padding = new Padding(20, 16, 20, 18);
            pnlPaymentsCard.BackColor = Theme.Surface;
            pnlPaymentsCard.Height = 270;
            pnlPaymentsCard.Paint += PaintCardBorder;
            lblPaymentsTitle.ForeColor = Theme.Navy;
            ThemeManager.StyleDataGridView(dgvPayments);

            // DockStyle.Top stacks bottom-up in Controls.Add order.
            pnlScrollHost.Controls.Add(pnlPaymentsCard);
            pnlScrollHost.Controls.Add(CreateSpacer(14));
            pnlScrollHost.Controls.Add(pnlFeaturesCard);
            pnlScrollHost.Controls.Add(CreateSpacer(14));
            pnlScrollHost.Controls.Add(_pnlQuotas);
            pnlScrollHost.Controls.Add(CreateSpacer(14));
            pnlScrollHost.Controls.Add(_pnlHero);
        }

        private static Panel CreateSpacer(int height) => new Panel { Dock = DockStyle.Top, Height = height, BackColor = Color.Transparent };

        private static Panel CreateCardPanel(int height)
        {
            var p = new Panel
            {
                Dock = DockStyle.Top,
                Height = height,
                BackColor = Theme.Surface,
                Padding = new Padding(20, 16, 20, 16)
            };
            p.Paint += PaintCardBorder;
            return p;
        }

        private static void PaintCardBorder(object sender, PaintEventArgs e)
        {
            var p = sender as Control;
            if (p == null) return;
            using (var pen = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null || _isLoading) return;
            _isLoading = true;
            try
            {
                TenantSubscriptionInfoDto info = await _apiClient.GetJsonAsync<TenantSubscriptionInfoDto>("api/tenant/subscription");
                if (info == null) return;

                RenderHeroBanner(info);
                RenderQuotas(info);
                RenderFeatures(info);

                dgvPayments.DataSource = null;
                dgvPayments.DataSource = info.RecentPayments ?? new List<TenantSubscriptionPaymentItemDto>();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
            finally { _isLoading = false; }
        }

        private void RenderHeroBanner(TenantSubscriptionInfoDto info)
        {
            _pnlHero.Controls.Clear();

            Color badgeColor = string.Equals(info.Status, "Active", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(22, 163, 74)
                : (string.Equals(info.Status, "Trial", StringComparison.OrdinalIgnoreCase)
                    ? Color.FromArgb(14, 165, 233)
                    : Color.FromArgb(220, 38, 38));

            var topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 74,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));

            var leftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            leftFlow.Controls.Add(new Label
            {
                Text = "ACTIVE SUBSCRIPTION PLAN",
                Font = Theme.CaptionBoldFont,
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            });

            var titleRow = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            titleRow.Controls.Add(new Label
            {
                Text = info.PlanName ?? "Standard Plan",
                Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 0, 12, 0)
            });
            titleRow.Controls.Add(new Label
            {
                Text = "  " + (info.Status ?? "Active").ToUpperInvariant() + "  ",
                Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = badgeColor,
                AutoSize = true,
                Padding = new Padding(6, 3, 6, 3),
                Margin = new Padding(0, 7, 0, 0)
            });
            leftFlow.Controls.Add(titleRow);

            var rightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            rightFlow.Controls.Add(new Label
            {
                Text = string.Format("\u20B1{0:N2}", info.PriceAmount),
                Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 2)
            });
            rightFlow.Controls.Add(new Label
            {
                Text = string.Format("{0}  \u2022  {1} day(s) remaining", info.BillingPeriod, Math.Max(0, info.DaysRemaining)),
                Font = Theme.CaptionFont,
                ForeColor = Color.FromArgb(203, 213, 225),
                AutoSize = true
            });

            topGrid.Controls.Add(leftFlow, 0, 0);
            topGrid.Controls.Add(rightFlow, 1, 0);

            double totalDays = Math.Max(1, (info.EndDate - info.StartDate).TotalDays);
            double elapsedDays = Math.Max(0, Math.Min(totalDays, (DateTime.Now - info.StartDate).TotalDays));
            double ratio = elapsedDays / totalDays;

            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.Transparent };
            var lblDates = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Font = Theme.CaptionFont,
                ForeColor = Color.FromArgb(203, 213, 225),
                Text = string.Format("Billing Cycle: {0:MMMM dd, yyyy}  \u2192  {1:MMMM dd, yyyy}", info.StartDate, info.EndDate)
            };
            var bar = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Color.FromArgb(51, 65, 85) };
            bar.Paint += (s, e) =>
            {
                int fillW = (int)Math.Round(bar.Width * ratio);
                using (var br = new SolidBrush(badgeColor))
                    e.Graphics.FillRectangle(br, 0, 0, Math.Max(4, fillW), bar.Height);
            };
            bottomPanel.Controls.Add(lblDates);
            bottomPanel.Controls.Add(bar);

            _pnlHero.Controls.Add(bottomPanel);
            _pnlHero.Controls.Add(topGrid);
        }

        private void RenderQuotas(TenantSubscriptionInfoDto info)
        {
            _pnlQuotas.Controls.Clear();

            var lblHead = new Label
            {
                Text = "Plan Usage & Quotas",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
                ForeColor = Theme.Navy
            };

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            bool unlimitedBranches = info.MaxBranches >= 999;
            bool unlimitedUsers = info.MaxUsers >= 500;

            grid.Controls.Add(BuildQuotaMeter(
                "Active Branches",
                info.ActiveBranches,
                info.MaxBranches,
                unlimitedBranches,
                Theme.TealDeep), 0, 0);

            grid.Controls.Add(BuildQuotaMeter(
                "Active Users",
                info.ActiveUsers,
                info.MaxUsers,
                unlimitedUsers,
                Theme.SlateBlue), 1, 0);

            _pnlQuotas.Controls.Add(grid);
            _pnlQuotas.Controls.Add(lblHead);
        }

        private static Panel BuildQuotaMeter(string label, int used, int max, bool isUnlimited, Color accent)
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 18, 0),
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(14, 10, 14, 10)
            };
            container.Paint += PaintCardBorder;

            string rightText = isUnlimited
                ? string.Format("{0} used  (Unlimited)", used)
                : string.Format("{0} / {1}", used, max);

            var top = new Panel { Dock = DockStyle.Top, Height = 24, BackColor = Color.Transparent };
            top.Controls.Add(new Label
            {
                Text = label,
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.Navy
            });
            top.Controls.Add(new Label
            {
                Text = rightText,
                Dock = DockStyle.Right,
                AutoSize = true,
                Font = Theme.CaptionBoldFont,
                ForeColor = accent
            });

            double pct = isUnlimited ? 0.25 : (max > 0 ? Math.Min(1.0, (double)used / max) : 0.0);
            Color barColor = (!isUnlimited && pct >= 0.9) ? Theme.Danger : accent;

            var barHost = new Panel { Dock = DockStyle.Bottom, Height = 10, BackColor = Color.FromArgb(226, 232, 240) };
            barHost.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int w = (int)Math.Round(barHost.Width * pct);
                using (var br = new SolidBrush(barColor))
                    e.Graphics.FillRectangle(br, 0, 0, Math.Max(used > 0 ? 6 : 0, w), barHost.Height);
            };

            container.Controls.Add(top);
            container.Controls.Add(barHost);
            return container;
        }

        private void RenderFeatures(TenantSubscriptionInfoDto info)
        {
            _tblFeatures.Controls.Clear();
            _tblFeatures.RowStyles.Clear();

            List<string> features = info.IncludedFeatures ?? new List<string>();
            int rowCount = (int)Math.Ceiling(features.Count / 2.0);
            _tblFeatures.RowCount = Math.Max(1, rowCount);

            for (int i = 0; i < features.Count; i++)
            {
                string feat = features[i];
                bool isExcluded = feat.StartsWith("No ", StringComparison.OrdinalIgnoreCase);
                int row = i / 2;
                int col = i % 2;

                if (_tblFeatures.RowStyles.Count <= row)
                    _tblFeatures.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                var lbl = new Label
                {
                    AutoSize = true,
                    Font = isExcluded ? Theme.BodyFont : Theme.CaptionBoldFont,
                    ForeColor = isExcluded ? Theme.TextSecondary : Theme.Navy,
                    Text = (isExcluded ? "\u2717  " : "\u2713  ") + feat,
                    Padding = new Padding(6, 5, 12, 5),
                    Margin = new Padding(0, 2, 12, 2)
                };
                _tblFeatures.Controls.Add(lbl, col, row);
            }

            pnlFeaturesCard.Height = Math.Max(150, 70 + (rowCount * 32));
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
            else if (e.ColumnIndex == colStatus.Index && e.Value is string st)
            {
                if (st.Equals("Paid", StringComparison.OrdinalIgnoreCase) || st.Equals("Completed", StringComparison.OrdinalIgnoreCase))
                    e.CellStyle.ForeColor = Theme.Success;
                else if (st.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                    e.CellStyle.ForeColor = Theme.Warning;
                else if (st.Equals("Failed", StringComparison.OrdinalIgnoreCase))
                    e.CellStyle.ForeColor = Theme.Danger;
            }
        }
    }
}
