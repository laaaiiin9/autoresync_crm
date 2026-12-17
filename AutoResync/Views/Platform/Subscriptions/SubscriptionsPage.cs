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

namespace AutoResync.Views.Platform.Subscriptions
{
    public partial class SubscriptionsPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<SubscriptionDto> _service;
        private readonly PlatformLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private List<SubscriptionDto> _currentItems = new List<SubscriptionDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public SubscriptionsPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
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
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MM-dd-yyyy"); e.FormattingApplied = true; }
            var item = dgvItems.Rows[e.RowIndex].DataBoundItem as SubscriptionDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }
    }
}
