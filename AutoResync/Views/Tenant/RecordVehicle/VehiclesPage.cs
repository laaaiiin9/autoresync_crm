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

namespace AutoResync.Views.Tenant.Vehicles
{
    public partial class VehiclesPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly TenantCrudApiService<VehicleDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
#if NET
        private readonly LocalVehicleStore _localStore;
        private readonly LocalCustomerStore _localCustomers;
#endif
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public VehiclesPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboType.Items.Count > 0) cboType.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public VehiclesPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<VehicleDto>(apiClient, "api/vehicles");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
#if NET
            _localStore = new LocalVehicleStore();
            _localCustomers = new LocalCustomerStore();
#endif

            btnAdd.Visible = UserSession.HasPermission("vehicles.create");
            btnEdit.Visible = UserSession.HasPermission("vehicles.update");
            btnDeactivate.Visible = UserSession.HasPermission("vehicles.soft_delete");
            btnRestore.Visible = UserSession.HasPermission("vehicles.restore");
            cboRecordScope.Visible = UserSession.HasPermission("vehicles.restore") || UserSession.HasPermission("vehicles.soft_delete");
        }

        private VehicleDto SelectedItem
        {
            get { return dgvVehicles.SelectedRows.Count > 0 ? dgvVehicles.SelectedRows[0].DataBoundItem as VehicleDto : null; }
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
                if (cboType.SelectedIndex > 0) extra["vehicleType"] = cboType.SelectedItem.ToString();
                LookupItem selBranch = cboBranch.SelectedItem as LookupItem;
                if (selBranch != null && !string.IsNullOrWhiteSpace(selBranch.Value)) extra["branchId"] = selBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
#if NET
                LookupItem localBranch = cboBranch.SelectedItem as LookupItem;
                int? localBranchId = localBranch != null && int.TryParse(localBranch.Value, out int parsedBranch)
                    ? parsedBranch
                    : (int?)null;
                string localType = cboType.SelectedIndex > 0 ? cboType.SelectedItem.ToString() : null;
                PagedResultDto<VehicleDto> localPage = await _localStore.TryGetPagedAsync(
                    _currentPage, PageSize, search, IncludeArchived, localBranchId, localType);
                bool preferLocal = localPage != null && (localPage.TotalCount > 0 || UserSession.IsOfflineMode || (AutoResync.Services.Sync.CloudSyncManager.Current != null && !AutoResync.Services.Sync.CloudSyncManager.Current.IsOnline));
                if (preferLocal)
                {
                    BindLocalVehicles(localPage);
                    return;
                }
#endif
                PagedResultDto<VehicleDto> page;
                try
                {
                    page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                }
                catch (System.Net.Http.HttpRequestException)
                {
#if NET
                    if (localPage != null)
                    {
                        BindLocalVehicles(localPage);
                        return;
                    }
#endif
                    throw;
                }
                List<VehicleDto> fetched = page != null && page.Items != null ? page.Items : new List<VehicleDto>();
                List<VehicleDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvVehicles.DataSource = null;
                dgvVehicles.DataSource = items;
                UpdatePagination(totalCount);
                UpdateActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoading = false; }
        }

        private void BindLocalVehicles(PagedResultDto<VehicleDto> localPage)
        {
            List<VehicleDto> localFetched = localPage.Items ?? new List<VehicleDto>();
            List<VehicleDto> localItems = ShowArchivedOnly
                ? localFetched.FindAll(x => x.IsDeleted)
                : localFetched;
            int localTotal = ShowArchivedOnly ? localItems.Count : localPage.TotalCount;
            _totalPages = localPage.TotalPages > 0 ? localPage.TotalPages : 1;
            dgvVehicles.DataSource = null;
            dgvVehicles.DataSource = localItems;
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
            VehicleDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            btnEdit.Enabled = hasSel && !isArch;
            btnDeactivate.Enabled = hasSel && !isArch;
            btnRestore.Enabled = hasSel && isArch;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvVehicles_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvVehicles_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvVehicles.Rows.Count) return;
            var item = dgvVehicles.Rows[e.RowIndex].DataBoundItem as VehicleDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> customers;
            try
            {
                customers = await _lookups.GetCustomersAsync();
            }
            catch
            {
#if NET
                customers = await _localCustomers.GetLookupAsync();
#else
                customers = new List<LookupItem>();
#endif
            }
            if (customers.Count == 0) { _notify?.Invoke("Please add a customer first before registering a vehicle.", ToastLevel.Warning); return; }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "CustomerId", Label = "Customer", LookupOptions = customers, Required = true },
                new ModalFieldSpec { Key = "PlateNumber", Label = "Plate Number", Required = true },
                new ModalFieldSpec { Key = "Make", Label = "Make (e.g. Toyota)", Required = true },
                new ModalFieldSpec { Key = "Model", Label = "Model (e.g. Vios)", Required = true },
                new ModalFieldSpec { Key = "Year", Label = "Year", InitialValue = DateTime.Now.Year.ToString(), Required = true },
                new ModalFieldSpec { Key = "VehicleType", Label = "Vehicle Type", Options = new[] { "Sedan", "SUV", "Pickup", "Van", "Hatchback", "Motorcycle", "Truck" } },
                new ModalFieldSpec { Key = "Color", Label = "Color" }
            };

            using (var modal = new SimpleFormModal("Register Vehicle", "Save Vehicle", fields, async v =>
            {
#if NET
                if (await _localStore.CreateAsync(
                    int.Parse(v["CustomerId"]), v["PlateNumber"], v["Make"], v["Model"],
                    int.Parse(v["Year"]), v["VehicleType"], v["Color"]))
                {
                    _notify?.Invoke("Vehicle saved locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.CreateAsync(new { CustomerId = int.Parse(v["CustomerId"]), PlateNumber = v["PlateNumber"], Make = v["Make"], Model = v["Model"], Year = int.Parse(v["Year"]), VehicleType = v["VehicleType"], Color = string.IsNullOrWhiteSpace(v["Color"]) ? null : v["Color"], IsActive = true });
            }, 480, 540))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Vehicle registered successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            VehicleDto item = SelectedItem;
            if (item == null) return;
            List<LookupItem> customers;
            try
            {
                customers = await _lookups.GetCustomersAsync();
            }
            catch
            {
#if NET
                customers = await _localCustomers.GetLookupAsync();
#else
                customers = new List<LookupItem>();
#endif
            }
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "CustomerId", Label = "Customer", LookupOptions = customers, InitialValue = item.CustomerId.ToString(), Required = true },
                new ModalFieldSpec { Key = "PlateNumber", Label = "Plate Number", InitialValue = item.PlateNumber, Required = true },
                new ModalFieldSpec { Key = "Make", Label = "Make", InitialValue = item.Make, Required = true },
                new ModalFieldSpec { Key = "Model", Label = "Model", InitialValue = item.Model, Required = true },
                new ModalFieldSpec { Key = "Year", Label = "Year", InitialValue = item.Year.ToString(), Required = true },
                new ModalFieldSpec { Key = "VehicleType", Label = "Vehicle Type", InitialValue = item.VehicleType, Options = new[] { "Sedan", "SUV", "Pickup", "Van", "Hatchback", "Motorcycle", "Truck" } },
                new ModalFieldSpec { Key = "Color", Label = "Color", InitialValue = item.Color }
            };

            using (var modal = new SimpleFormModal("Edit Vehicle", "Save Changes", fields, async v =>
            {
#if NET
                if (await _localStore.UpdateAsync(
                    item.Id, int.Parse(v["CustomerId"]), v["PlateNumber"], v["Make"],
                    v["Model"], int.Parse(v["Year"]), v["VehicleType"], v["Color"], item.IsActive))
                {
                    _notify?.Invoke("Vehicle updated locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.UpdateAsync(item.Id, new { CustomerId = int.Parse(v["CustomerId"]), PlateNumber = v["PlateNumber"], Make = v["Make"], Model = v["Model"], Year = int.Parse(v["Year"]), VehicleType = v["VehicleType"], Color = string.IsNullOrWhiteSpace(v["Color"]) ? null : v["Color"], IsActive = item.IsActive });
            }, 480, 540))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Vehicle updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            VehicleDto item = SelectedItem;
            if (item == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Vehicle", item.PlateNumber + " (" + item.Make + " " + item.Model + ")", "Vehicle repair job history will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try
            {
#if NET
                if (await _localStore.SoftDeleteAsync(item.Id))
                {
                    _notify?.Invoke("Vehicle archived locally and queued for synchronization.", ToastLevel.Success);
                    await RefreshDataAsync();
                    return;
                }
#endif
                await _service.SoftDeleteAsync(item.Id);
                _notify?.Invoke("Vehicle archived.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            VehicleDto item = SelectedItem;
            if (item == null) return;
            try
            {
#if NET
                if (await _localStore.RestoreAsync(item.Id))
                {
                    _notify?.Invoke("Vehicle restored locally and queued for synchronization.", ToastLevel.Success);
                    await RefreshDataAsync();
                    return;
                }
#endif
                await _service.RestoreAsync(item.Id);
                _notify?.Invoke("Vehicle restored.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
