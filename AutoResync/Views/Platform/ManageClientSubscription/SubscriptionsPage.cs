using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Platform;
using AutoResync.Services.Tenant;
using AutoResync.Themes;

namespace AutoResync.Views.Platform.Subscriptions
{
    public partial class SubscriptionsPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<SubscriptionDto> _service;
        private readonly PlatformLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private List<SubscriptionDto> _currentItems = new List<SubscriptionDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        private TabControl _tabControl;
        private TabPage _tabSubscriptions;
        private TabPage _tabPaymentHistory;
        private TextBox _txtHistSearch;
        private DataGridView _dgvHistory;
        private Label _lblHistCount;
        private Label _lblHistPageInfo;
        private Button _btnHistPrev;
        private Button _btnHistNext;
        private int _histPage = 1;
        private int _histTotalPages = 1;
        private bool _isLoadingHistory;

        public SubscriptionsPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
            InitializePaymentHistoryTabs();
        }

        private void InitializePaymentHistoryTabs()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;

            _tabControl = new TabControl { Name = "tabSubscriptionsHost", Dock = DockStyle.Fill };
            _tabSubscriptions = new TabPage("Subscriptions") { BackColor = Theme.Surface, Padding = new Padding(8, 8, 8, 8) };
            _tabPaymentHistory = new TabPage("Sales / Payment History") { BackColor = Theme.Surface, Padding = new Padding(8, 8, 8, 8) };

            Controls.Remove(dgvItems);
            Controls.Remove(flpActions);
            Controls.Remove(pnlToolbar);
            Controls.Remove(pnlPagination);

            _tabSubscriptions.Controls.Add(dgvItems);
            _tabSubscriptions.Controls.Add(flpActions);
            _tabSubscriptions.Controls.Add(pnlToolbar);
            _tabSubscriptions.Controls.Add(pnlPagination);

            var histToolbar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Theme.Surface, Padding = new Padding(12, 10, 12, 10) };
            _txtHistSearch = new TextBox { Location = new Point(12, 12), Size = new Size(250, 26), BorderStyle = BorderStyle.FixedSingle };
            _txtHistSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _histPage = 1; await RefreshPaymentHistoryAsync(); } };
            var btnHistSearch = new Button { Name = "btnSubHistSearch", Text = "Search", Location = new Point(270, 10), Size = new Size(80, 30) };
            btnHistSearch.Click += async (s, e) => { _histPage = 1; await RefreshPaymentHistoryAsync(); };
            var btnHistRefresh = new Button { Name = "btnSubHistRefresh", Text = "Refresh", Location = new Point(358, 10), Size = new Size(84, 30) };
            btnHistRefresh.Click += async (s, e) => await RefreshPaymentHistoryAsync();
            histToolbar.Controls.AddRange(new Control[] { _txtHistSearch, btnHistSearch, btnHistRefresh });

            _dgvHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date Paid", DataPropertyName = "PaidAt", FillWeight = 115 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Reference", DataPropertyName = "ReferenceNumber", FillWeight = 120 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Company", DataPropertyName = "CompanyName", FillWeight = 135 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Plan", DataPropertyName = "PlanName", FillWeight = 95 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Billing", DataPropertyName = "BillingPeriod", FillWeight = 80 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Method", DataPropertyName = "PaymentMethod", FillWeight = 85 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Amount", DataPropertyName = "Amount", FillWeight = 85 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 75 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notes", DataPropertyName = "Notes", FillWeight = 130 });
            _dgvHistory.CellFormatting += (s, e) =>
            {
                if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToLocalTime().ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
                else if (e.Value is decimal dec) { e.Value = string.Format("\u20B1{0:N2}", dec); e.FormattingApplied = true; }
            };

            var histPager = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Theme.Surface, Padding = new Padding(14, 8, 14, 8) };
            _lblHistCount = new Label { Dock = DockStyle.Left, Width = 240, Text = "Showing 0 of 0", TextAlign = ContentAlignment.MiddleLeft };
            var flpHistPager = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
            _btnHistPrev = new Button { Name = "btnSubHistPrev", Text = "Previous", Size = new Size(80, 30), Enabled = false };
            _btnHistPrev.Click += async (s, e) => { if (_histPage > 1) { _histPage--; await RefreshPaymentHistoryAsync(); } };
            _lblHistPageInfo = new Label { AutoSize = true, Text = "Page 1 of 1", Margin = new Padding(8, 6, 8, 0) };
            _btnHistNext = new Button { Name = "btnSubHistNext", Text = "Next", Size = new Size(74, 30), Enabled = false };
            _btnHistNext.Click += async (s, e) => { if (_histPage < _histTotalPages) { _histPage++; await RefreshPaymentHistoryAsync(); } };
            flpHistPager.Controls.AddRange(new Control[] { _btnHistPrev, _lblHistPageInfo, _btnHistNext });
            histPager.Controls.Add(flpHistPager);
            histPager.Controls.Add(_lblHistCount);

            _tabPaymentHistory.Controls.Add(_dgvHistory);
            _tabPaymentHistory.Controls.Add(histToolbar);
            _tabPaymentHistory.Controls.Add(histPager);

            _tabControl.TabPages.Add(_tabSubscriptions);
            _tabControl.TabPages.Add(_tabPaymentHistory);
            _tabControl.SelectedIndexChanged += async (s, e) =>
            {
                if (_tabControl.SelectedTab == _tabPaymentHistory) await RefreshPaymentHistoryAsync();
            };

            Controls.Add(_tabControl);
            _tabControl.BringToFront();
        }

        private async Task RefreshPaymentHistoryAsync()
        {
            if (_apiClient == null || _isLoadingHistory) return;
            _isLoadingHistory = true;
            try
            {
                string search = (_txtHistSearch != null ? _txtHistSearch.Text : string.Empty).Trim();
                string url = string.Format("api/platform/subscriptions/payments?pageNumber={0}&pageSize={1}", _histPage, PageSize);
                if (!string.IsNullOrWhiteSpace(search)) url += "&search=" + Uri.EscapeDataString(search);

                PagedResultDto<SubscriptionPaymentHistoryDto> page = await _apiClient.GetJsonAsync<PagedResultDto<SubscriptionPaymentHistoryDto>>(url);
                List<SubscriptionPaymentHistoryDto> items = page != null && page.Items != null ? page.Items : new List<SubscriptionPaymentHistoryDto>();
                int totalCount = page != null ? page.TotalCount : 0;
                _histTotalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                _dgvHistory.DataSource = null;
                _dgvHistory.DataSource = items;

                int start = totalCount == 0 ? 0 : ((_histPage - 1) * PageSize) + 1;
                int end = Math.Min(_histPage * PageSize, totalCount);
                _lblHistCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
                _lblHistPageInfo.Text = string.Format("Page {0} of {1}", _histPage, _histTotalPages);
                _btnHistPrev.Enabled = _histPage > 1;
                _btnHistNext.Enabled = _histPage < _histTotalPages;
            }
            catch (Exception ex)
            {
                if (_notify != null) _notify.Invoke(ex.Message, ToastLevel.Error);
                else { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; }
            }
            finally { _isLoadingHistory = false; }
        }

        public SubscriptionsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<SubscriptionDto>(apiClient, "api/platform/subscriptions");
            _lookups = new PlatformLookupService(apiClient);
            _notify = notify;
        }

        private SubscriptionDto SelectedItem
        {
            get { return dgvItems.SelectedRows.Count > 0 ? dgvItems.SelectedRows[0].DataBoundItem as SubscriptionDto : null; }
        }

        private void ConfigureGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", FillWeight = 35 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Company", DataPropertyName = "CompanyName", FillWeight = 150 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Plan", DataPropertyName = "PlanName", FillWeight = 100 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Billing", DataPropertyName = "BillingPeriod", FillWeight = 80 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Price", DataPropertyName = "PriceAmount", FillWeight = 80 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "End Date", DataPropertyName = "EndDate", FillWeight = 100 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 85 });
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _isLoading) return;
            _isLoading = true;
            lblError.Visible = false;
            try
            {
                bool includeArchived = cboRecordScope.SelectedIndex != 0;
                bool archivedOnly = cboRecordScope.SelectedIndex == 1;
                PagedResultDto<SubscriptionDto> page = await _service.GetPagedAsync(_currentPage, PageSize, (txtSearch.Text ?? string.Empty).Trim(), includeArchived);
                List<SubscriptionDto> fetched = page != null && page.Items != null ? page.Items : new List<SubscriptionDto>();
                _currentItems = archivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                _totalCount = archivedOnly ? _currentItems.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvItems.DataSource = null;
                dgvItems.DataSource = _currentItems;
                int start = _totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
                int end = Math.Min(_currentPage * PageSize, _totalCount);
                lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _totalCount);
                lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
                btnPrev.Enabled = _currentPage > 1;
                btnNext.Enabled = _currentPage < _totalPages;
                UpdateActionButtons();
            }
            catch (Exception ex) { if (_notify != null) _notify.Invoke(ex.Message, ToastLevel.Error); else { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; } }
            finally { _isLoading = false; }
        }

        private void UpdateActionButtons()
        {
            SubscriptionDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            bool activeSel = hasSel && !isArch;
            btnDeactivate.Enabled = activeSel;
            btnRestore.Enabled = isArch;
            btnChangePlan.Enabled = activeSel;
            btnPay.Enabled = activeSel;
            btnSuspend.Enabled = activeSel;
            btnReactivate.Enabled = activeSel;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvItems_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private async void btnChangePlan_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            List<LookupItem> plans = await _lookups.GetSubscriptionPlansAsync();
            if (plans.Count == 0) { _notify?.Invoke("No active subscription plans available.", ToastLevel.Warning); return; }

            string currentBilling = "1 - Monthly";
            if (string.Equals(SelectedItem.BillingPeriod, "Quarterly", StringComparison.OrdinalIgnoreCase)) currentBilling = "2 - Quarterly";
            else if (string.Equals(SelectedItem.BillingPeriod, "Yearly", StringComparison.OrdinalIgnoreCase)) currentBilling = "3 - Yearly";

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "SubscriptionPlanId", Label = "Subscription Plan", LookupOptions = plans, InitialValue = SelectedItem.SubscriptionPlanId.ToString(), Required = true },
                new ModalFieldSpec { Key = "BillingPeriod", Label = "Billing Period", Options = new[] { "1 - Monthly", "2 - Quarterly", "3 - Yearly" }, InitialValue = currentBilling },
                new ModalFieldSpec { Key = "AutoRenew", Label = "Auto-Renew", IsCheckBox = true, InitialChecked = true },
                new ModalFieldSpec { Key = "Notes", Label = "Notes / Reason", IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Change Plan / Billing - " + SelectedItem.CompanyName, "Apply Change", fields, async v =>
            {
                int billing = int.Parse(v["BillingPeriod"].Split('-')[0].Trim());
                await _apiClient.PutJsonAsync<object, SubscriptionDto>(
                    "api/platform/subscriptions/" + SelectedItem.Id + "/change-plan",
                    new { SubscriptionPlanId = int.Parse(v["SubscriptionPlanId"]), BillingPeriod = billing, AutoRenew = v["AutoRenew"] == "true", Notes = v["Notes"] });
            }, 500, 440))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Subscription plan & billing updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnPay_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Amount", Label = string.Format("Payment Amount (Full Cycle Required - \u20B1{0:N2})", SelectedItem.PriceAmount), InitialValue = SelectedItem.PriceAmount.ToString("0.00"), Required = true, IsReadOnly = true },
                new ModalFieldSpec { Key = "PaymentMethod", Label = "Method", Options = new[] { "3 - BankTransfer", "2 - Card", "4 - EWallet", "1 - Cash" } },
                new ModalFieldSpec { Key = "Notes", Label = "Notes" }
            };

            using (var modal = new SimpleFormModal("Record Subscription Payment - " + SelectedItem.CompanyName, "Record", fields, async v =>
            {
                int method = int.Parse(v["PaymentMethod"].Split('-')[0].Trim());
                await _service.PostActionAsync(SelectedItem.Id + "/payments", new { Amount = SelectedItem.PriceAmount, PaymentMethod = method, Notes = v["Notes"] });
            }, 460, 360))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Subscription payment recorded.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnSuspend_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            try { await _service.PostActionAsync(SelectedItem.Id + "/suspend"); _notify?.Invoke("Subscription suspended.", ToastLevel.Warning); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnReactivate_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            try { await _service.PostActionAsync(SelectedItem.Id + "/reactivate"); _notify?.Invoke("Subscription reactivated.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Subscription", SelectedItem.CompanyName + " - " + SelectedItem.PlanName, "Company operational data is never deleted when a subscription is archived or cancelled."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(SelectedItem.Id); _notify?.Invoke("Subscription archived.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            try { await _service.RestoreAsync(SelectedItem.Id); _notify?.Invoke("Subscription restored.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvItems.Rows.Count) return;
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            var item = dgvItems.Rows[e.RowIndex].DataBoundItem as SubscriptionDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }
    }
}
