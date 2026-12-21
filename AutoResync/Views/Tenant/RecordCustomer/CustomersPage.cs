using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
#if NET
using AutoResync.Services.Local;
#endif

namespace AutoResync.Views.Tenant.Customers
{
    public partial class CustomersPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly TenantCrudApiService<CustomerDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
#if NET
        private readonly LocalCustomerStore _localStore;
#endif
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public CustomersPage()
        {
            InitializeComponent();
            dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colCreatedAt",
                HeaderText = "Created Date",
                DataPropertyName = "CreatedAt",
                FillWeight = 95F,
                ReadOnly = true
            });
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboActive.Items.Count > 0) cboActive.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public CustomersPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<CustomerDto>(apiClient, "api/customers");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
#if NET
            _localStore = new LocalCustomerStore();
#endif

            btnAdd.Visible = UserSession.HasPermission("customers.create");
            btnEdit.Visible = UserSession.HasPermission("customers.update");
            btnDeactivate.Visible = UserSession.HasPermission("customers.soft_delete");
            btnRestore.Visible = UserSession.HasPermission("customers.restore");
            cboRecordScope.Visible = UserSession.HasPermission("customers.restore") || UserSession.HasPermission("customers.soft_delete");

            if (UserSession.IsStarterPlan)
            {
                colLoyaltyPts.Visible = false;
                lblSubtitle.Text = "Manage customer profiles and visit history.";
            }
        }

        private CustomerDto SelectedItem
        {
            get { return dgvCustomers.SelectedRows.Count > 0 ? dgvCustomers.SelectedRows[0].DataBoundItem as CustomerDto : null; }
        }

        private bool IncludeArchived { get { return cboRecordScope.SelectedIndex != 0; } }
        private bool ShowArchivedOnly { get { return cboRecordScope.SelectedIndex == 1; } }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _isLoading) return;
            _isLoading = true;
            ShowError(null);
            try
            {
                if (!_branchesLoaded)
                {
                    _branchesLoaded = true;
                    try
                    {
                        List<LookupItem> branches = await _lookups.GetBranchesAsync();
#if NET
                        if (branches.Count == 0)
                            branches = await LocalBranchStore.GetLookupAsync();
#endif
                        foreach (LookupItem b in branches) cboBranch.Items.Add(b);
                    }
                    catch
                    {
#if NET
                        foreach (LookupItem b in await LocalBranchStore.GetLookupAsync()) cboBranch.Items.Add(b);
#endif
                    }
                }

                var extra = new Dictionary<string, string>();
                if (cboActive.SelectedIndex == 1) extra["isActive"] = "true";
                else if (cboActive.SelectedIndex == 2) extra["isActive"] = "false";
                LookupItem selBranch = cboBranch.SelectedItem as LookupItem;
                if (selBranch != null && !string.IsNullOrWhiteSpace(selBranch.Value)) extra["branchId"] = selBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
#if NET
                LookupItem localBranch = cboBranch.SelectedItem as LookupItem;
                int? localBranchId = localBranch != null && int.TryParse(localBranch.Value, out int parsedBranch)
                    ? parsedBranch
                    : (int?)null;
                PagedResultDto<CustomerDto> localPage = await _localStore.TryGetPagedAsync(
                    _currentPage,
                    PageSize,
                    search,
                    IncludeArchived,
                    localBranchId);
                bool preferLocal = localPage != null && (localPage.TotalCount > 0 || UserSession.IsOfflineMode || (AutoResync.Services.Sync.CloudSyncManager.Current != null && !AutoResync.Services.Sync.CloudSyncManager.Current.IsOnline));
                if (preferLocal)
                {
                    BindLocalCustomers(localPage);
                    return;
                }
#endif
                PagedResultDto<CustomerDto> page;
                try
                {
                    page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                }
                catch (System.Net.Http.HttpRequestException)
                {
#if NET
                    if (localPage != null)
                    {
                        BindLocalCustomers(localPage);
                        return;
                    }
#endif
                    throw;
                }
                List<CustomerDto> fetched = page != null && page.Items != null ? page.Items : new List<CustomerDto>();
                List<CustomerDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvCustomers.DataSource = null;
                dgvCustomers.DataSource = items;
                UpdatePagination(totalCount);
                UpdateActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoading = false; }
        }

        private void BindLocalCustomers(PagedResultDto<CustomerDto> localPage)
        {
            List<CustomerDto> localFetched = localPage.Items ?? new List<CustomerDto>();
            List<CustomerDto> localItems = ShowArchivedOnly
                ? localFetched.FindAll(x => x.IsDeleted)
                : localFetched;
            int localTotal = ShowArchivedOnly ? localItems.Count : localPage.TotalCount;
            _totalPages = localPage.TotalPages > 0 ? localPage.TotalPages : 1;
            dgvCustomers.DataSource = null;
            dgvCustomers.DataSource = localItems;
            UpdatePagination(localTotal);
            UpdateActionButtons();
        }

        private void ShowError(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                lblError.Text = string.Empty;
                lblError.Visible = false;
                return;
            }
            if (_notify != null)
            {
                lblError.Visible = false;
                _notify.Invoke(message, ToastLevel.Error);
                return;
            }
            lblError.Text = "Error: " + message;
            lblError.Visible = true;
        }

        private void UpdatePagination(int totalCount)
        {
            int start = totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
            int end = Math.Min(_currentPage * PageSize, totalCount);
            lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
            lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, Math.Max(1, _totalPages));
            btnPrev.Enabled = _currentPage > 1;
            btnNext.Enabled = _currentPage < _totalPages;
        }

        private void UpdateActionButtons()
        {
            CustomerDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            btnEdit.Enabled = hasSel && !isArch;
            btnDeactivate.Enabled = hasSel && !isArch;
            btnRestore.Enabled = hasSel && isArch;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }

        private async void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); }
        }

        private async void Filter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return;
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvCustomers_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvCustomers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvCustomers.Rows.Count) return;
            var item = dgvCustomers.Rows[e.RowIndex].DataBoundItem as CustomerDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches;
            try
            {
                branches = await _lookups.GetBranchesAsync();
#if NET
                if (branches.Count == 0) branches = await LocalBranchStore.GetLookupAsync();
#endif
            }
            catch
            {
#if NET
                branches = await LocalBranchStore.GetLookupAsync();
#else
                branches = new List<LookupItem>();
#endif
            }
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "FirstName", Label = "First Name", Required = true },
                new ModalFieldSpec { Key = "LastName", Label = "Last Name", Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "Email", Label = "Email Address" },
                new ModalFieldSpec { Key = "Address", Label = "Address", IsAddress = true }
            };

            using (var modal = new SimpleFormModal("Add Customer", "Save Customer", fields, async v =>
            {
#if NET
                if (await _localStore.CreateAsync(
                    int.Parse(v["BranchId"]),
                    "",
                    v["FirstName"],
                    v["LastName"],
                    v["ContactNumber"],
                    string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"],
                    string.IsNullOrWhiteSpace(v["Address"]) ? null : v["Address"]))
                {
                    _notify?.Invoke("Customer saved locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), CustomerCode = "", FirstName = v["FirstName"], LastName = v["LastName"], ContactNumber = v["ContactNumber"], Email = string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"], Address = string.IsNullOrWhiteSpace(v["Address"]) ? null : v["Address"], IsActive = true });
            }, 520, 560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Customer created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            CustomerDto item = SelectedItem;
            if (item == null) return;
            List<LookupItem> branches;
            try
            {
                branches = await _lookups.GetBranchesAsync();
#if NET
                if (branches.Count == 0) branches = await LocalBranchStore.GetLookupAsync();
#endif
            }
            catch
            {
#if NET
                branches = await LocalBranchStore.GetLookupAsync();
#else
                branches = new List<LookupItem>();
#endif
            }
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, InitialValue = item.BranchId.ToString(), Required = true },
                new ModalFieldSpec { Key = "FirstName", Label = "First Name", InitialValue = item.FirstName, Required = true },
                new ModalFieldSpec { Key = "LastName", Label = "Last Name", InitialValue = item.LastName, Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", InitialValue = item.ContactNumber, Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "Email", Label = "Email Address", InitialValue = item.Email },
                new ModalFieldSpec { Key = "Address", Label = "Address", InitialValue = item.Address, IsAddress = true }
            };

            using (var modal = new SimpleFormModal("Edit Customer", "Save Changes", fields, async v =>
            {
#if NET
                if (await _localStore.UpdateAsync(
                    item.Id,
                    int.Parse(v["BranchId"]),
                    item.CustomerCode,
                    v["FirstName"],
                    v["LastName"],
                    v["ContactNumber"],
                    string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"],
                    string.IsNullOrWhiteSpace(v["Address"]) ? null : v["Address"],
                    item.IsActive))
                {
                    _notify?.Invoke("Customer updated locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.UpdateAsync(item.Id, new { BranchId = int.Parse(v["BranchId"]), CustomerCode = item.CustomerCode, FirstName = v["FirstName"], LastName = v["LastName"], ContactNumber = v["ContactNumber"], Email = string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"], Address = string.IsNullOrWhiteSpace(v["Address"]) ? null : v["Address"], IsActive = item.IsActive });
            }, 520, 560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Customer updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            CustomerDto item = SelectedItem;
            if (item == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Customer", item.FullName, "Their repair history and payment records will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try
            {
#if NET
                if (await _localStore.SoftDeleteAsync(item.Id))
                {
                    _notify?.Invoke("Customer archived locally and queued for synchronization.", ToastLevel.Success);
                    await RefreshDataAsync();
                    return;
                }
#endif
                await _service.SoftDeleteAsync(item.Id);
                _notify?.Invoke("Customer archived.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            CustomerDto item = SelectedItem;
            if (item == null) return;
            try
            {
#if NET
                if (await _localStore.RestoreAsync(item.Id))
                {
                    _notify?.Invoke("Customer restored locally and queued for synchronization.", ToastLevel.Success);
                    await RefreshDataAsync();
                    return;
                }
#endif
                await _service.RestoreAsync(item.Id);
                _notify?.Invoke("Customer restored.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
