using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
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
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Equipment
{
    public partial class EquipmentPage : UserControl, IModuleView
    {
        private const int PageSize = 10;

        private static readonly string[] EquipmentCategories =
        {
            "Diagnostic",
            "Lifting & Hydraulic",
            "Hand Tools",
            "Power Tools",
            "Electrical & Battery",
            "Body & Paint",
            "Air & Lubrication",
            "Safety & Measuring",
            "Specialty Tools"
        };

        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<EquipmentDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        private int _reqPage = 1;
        private int _reqTotalPages = 1;
        private bool _isLoadingRequests;

        public EquipmentPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public EquipmentPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<EquipmentDto>(apiClient, "api/equipment");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            bool canManage = UserSession.HasPermission("equipment.manage");
            btnAdd.Visible = canManage;
            btnEdit.Visible = canManage;
            btnDeactivate.Visible = canManage;
            btnRestore.Visible = canManage;

            // Only Mechanics can request tools (Owner/Manager manage & approve requests)
            btnRequestTool.Visible = !canManage && UserSession.HasPermission("equipment.request");
            btnApproveRequest.Visible = canManage;
            // Mechanic sees "Submit Return"; Owner/Manager sees "Verify Return" (with condition check)
            btnSubmitReturn.Visible = !canManage && UserSession.HasPermission("equipment.return");
            btnReturnTool.Visible = canManage;

            UpdateActionButtons();
            UpdateRequestActionButtons();
        }

        private EquipmentDto SelectedItem
        {
            get { return dgvEquipment.SelectedRows.Count > 0 ? dgvEquipment.SelectedRows[0].DataBoundItem as EquipmentDto : null; }
        }

        private EquipmentRequestDto SelectedRequest
        {
            get { return dgvRequests.SelectedRows.Count > 0 ? dgvRequests.SelectedRows[0].DataBoundItem as EquipmentRequestDto : null; }
        }

        private bool IncludeArchived { get { return cboRecordScope.SelectedIndex != 0; } }
        private bool ShowArchivedOnly { get { return cboRecordScope.SelectedIndex == 1; } }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return;
            await RefreshInventoryAsync();
            if (tabControl.SelectedTab == tabRequests)
            {
                await RefreshRequestsAsync();
            }
        }

        private async Task RefreshInventoryAsync()
        {
            if (_service == null || _isLoading) return;
            _isLoading = true;
            ShowError(null);
            try
            {
                if (!_branchesLoaded)
                {
                    _branchesLoaded = true;
                    try { foreach (LookupItem b in await _lookups.GetBranchesAsync()) cboBranch.Items.Add(b); }
                    catch { }
                }

                var extra = new Dictionary<string, string>();
                if (cboStatus.SelectedIndex > 0) extra["status"] = cboStatus.SelectedItem.ToString();
                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                if (selectedBranch != null && !string.IsNullOrWhiteSpace(selectedBranch.Value)) extra["branchId"] = selectedBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<EquipmentDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                List<EquipmentDto> fetched = page != null && page.Items != null ? page.Items : new List<EquipmentDto>();
                List<EquipmentDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvEquipment.DataSource = null;
                dgvEquipment.DataSource = items;
                UpdatePagination(totalCount);
                UpdateActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoading = false; }
        }

        private async Task RefreshRequestsAsync()
        {
            if (_apiClient == null || _isLoadingRequests) return;
            _isLoadingRequests = true;
            ShowError(null);
            try
            {
                string url = string.Format("api/equipment-requests?pageNumber={0}&pageSize={1}", _reqPage, PageSize);
                PagedResultDto<EquipmentRequestDto> page = await _apiClient.GetJsonAsync<PagedResultDto<EquipmentRequestDto>>(url);
                List<EquipmentRequestDto> items = page != null && page.Items != null ? page.Items : new List<EquipmentRequestDto>();
                int totalCount = page != null ? page.TotalCount : 0;
                _reqTotalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvRequests.DataSource = null;
                dgvRequests.DataSource = items;

                int start = totalCount == 0 ? 0 : ((_reqPage - 1) * PageSize) + 1;
                int end = Math.Min(_reqPage * PageSize, totalCount);
                lblReqCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
                lblReqPageInfo.Text = string.Format("Page {0} of {1}", _reqPage, Math.Max(1, _reqTotalPages));
                btnReqPrev.Enabled = _reqPage > 1;
                btnReqNext.Enabled = _reqPage < _reqTotalPages;
                UpdateRequestActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoadingRequests = false; }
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
            EquipmentDto item = SelectedItem;
            bool hasRow = item != null;
            bool archived = hasRow && item.IsDeleted;
            btnEdit.Enabled = hasRow && !archived;
            btnDeactivate.Enabled = hasRow && !archived;
            btnRestore.Enabled = hasRow && archived;
        }

        private void UpdateRequestActionButtons()
        {
            EquipmentRequestDto req = SelectedRequest;
            bool hasReq = req != null && !req.IsDeleted;
            bool isPending = hasReq && string.Equals(req.Status, "Pending", StringComparison.OrdinalIgnoreCase);
            bool isCheckedOut = hasReq && string.Equals(req.Status, "CheckedOut", StringComparison.OrdinalIgnoreCase);
            bool isReturnPending = hasReq && string.Equals(req.Status, "ReturnPending", StringComparison.OrdinalIgnoreCase);

            btnApproveRequest.Enabled = isPending;
            btnSubmitReturn.Enabled = isCheckedOut;
            btnReturnTool.Enabled = isReturnPending || isCheckedOut;
        }

        private async void tabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
            if (tabControl.SelectedTab == tabRequests)
                await RefreshRequestsAsync();
            else
                await RefreshInventoryAsync();
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshInventoryAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshInventoryAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshInventoryAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshInventoryAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshInventoryAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshInventoryAsync(); } }
        private void dgvEquipment_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvEquipment_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MM-dd-yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvEquipment.Rows.Count) return;
            var item = dgvEquipment.Rows[e.RowIndex].DataBoundItem as EquipmentDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.ForeColor = AppTheme.SecondaryText;
                e.CellStyle.BackColor = Color.FromArgb(248, 249, 250);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "Name", Label = "Tool / Equipment Name", Required = true },
                new ModalFieldSpec { Key = "Category", Label = "Category", Options = EquipmentCategories, Required = true },
                new ModalFieldSpec { Key = "Condition", Label = "Condition", Options = new[] { "Good", "Fair", "Needs Maintenance" } },
                new ModalFieldSpec { Key = "TotalQuantity", Label = "Total Quantity", InitialValue = "1", Required = true }
            };

            using (var modal = new SimpleFormModal("Register Equipment", "Save Equipment", fields, async v =>
            {
                string autoCode = "EQ-" + DateTime.UtcNow.ToString("yyMMddHHmmss");
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), EquipmentCode = autoCode, Name = v["Name"], Category = v["Category"], Condition = v["Condition"], Status = 1, TotalQuantity = int.Parse(v["TotalQuantity"]) });
            }, 480, 440))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Equipment registered successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshInventoryAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            EquipmentDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Name", Label = "Name", InitialValue = item.Name, Required = true },
                new ModalFieldSpec { Key = "Category", Label = "Category", InitialValue = item.Category, Options = EquipmentCategories, Required = true },
                new ModalFieldSpec { Key = "Condition", Label = "Condition", InitialValue = item.Condition, Options = new[] { "Good", "Fair", "Needs Maintenance" } },
                new ModalFieldSpec { Key = "TotalQuantity", Label = "Total Quantity", InitialValue = item.TotalQuantity.ToString(), Required = true }
            };

            using (var modal = new SimpleFormModal("Edit Equipment", "Save Changes", fields, async v =>
            {
                await _service.UpdateAsync(item.Id, new { BranchId = item.BranchId, EquipmentCode = item.EquipmentCode, Name = v["Name"], Category = v["Category"], Condition = v["Condition"], Status = 1, TotalQuantity = int.Parse(v["TotalQuantity"]) });
            }, 460, 400))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Equipment updated successfully.", ToastLevel.Success);
                    await RefreshInventoryAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            EquipmentDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var confirm = new SoftDeleteConfirmDialog("Equipment", item.Name, "Equipment borrowing and maintenance history will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Equipment archived successfully.", ToastLevel.Success); await RefreshInventoryAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            EquipmentDto item = SelectedItem;
            if (item == null || !item.IsDeleted) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Equipment restored successfully.", ToastLevel.Success); await RefreshInventoryAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        // --- Tool Requests & Returns Tab Handlers ---
        private void dgvRequests_SelectionChanged(object sender, EventArgs e) { UpdateRequestActionButtons(); }

        private void dgvRequests_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MM-dd-yyyy"); e.FormattingApplied = true; }
        }

        private async void btnReqRefresh_Click(object sender, EventArgs e) { await RefreshRequestsAsync(); }
        private async void btnReqPrev_Click(object sender, EventArgs e) { if (_reqPage > 1) { _reqPage--; await RefreshRequestsAsync(); } }
        private async void btnReqNext_Click(object sender, EventArgs e) { if (_reqPage < _reqTotalPages) { _reqPage++; await RefreshRequestsAsync(); } }

        private async void btnRequestTool_Click(object sender, EventArgs e)
        {
            try
            {
                List<LookupItem> branches = await _lookups.GetBranchesAsync();
                bool canPickEmployee = UserSession.HasPermission("users.manage");
                List<LookupItem> employees = canPickEmployee ? await _lookups.GetEmployeesAsync() : new List<LookupItem>();

                List<LookupItem> jobs = new List<LookupItem>();
                try { jobs = await _lookups.GetRepairJobsAsync(); } catch { }
                jobs.Insert(0, new LookupItem { Value = string.Empty, Label = "(None - General Shop Use)" });

                PagedResultDto<EquipmentDto> eqPage = await _service.GetPagedAsync(1, 100, string.Empty, false);
                List<LookupItem> equipmentOptions = (eqPage != null && eqPage.Items != null ? eqPage.Items : new List<EquipmentDto>())
                    .Where(eq => !eq.IsDeleted && eq.AvailableQuantity > 0)
                    .Select(eq => new LookupItem
                    {
                        Value = eq.Id.ToString(),
                        Label = string.Format("{0} ({1} - {2} available)", eq.Name, eq.Category, eq.AvailableQuantity)
                    })
                    .ToList();

                if (equipmentOptions.Count == 0)
                {
                    _notify?.Invoke("No available tools or equipment to request right now.", ToastLevel.Warning);
                    return;
                }

                var fields = new List<ModalFieldSpec>
                {
                    new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true }
                };

                if (canPickEmployee && employees.Count > 0)
                {
                    fields.Add(new ModalFieldSpec { Key = "RequestedByEmployeeId", Label = "Requested By (Employee / Mechanic)", LookupOptions = employees, Required = true });
                }

                fields.Add(new ModalFieldSpec { Key = "EquipmentId", Label = "Tool / Equipment", LookupOptions = equipmentOptions, Required = true });
                fields.Add(new ModalFieldSpec { Key = "Quantity", Label = "Quantity", InitialValue = "1", Required = true });
                fields.Add(new ModalFieldSpec { Key = "RepairJobId", Label = "Linked Repair Job (Optional)", LookupOptions = jobs });
                fields.Add(new ModalFieldSpec { Key = "Purpose", Label = "Purpose / Notes", IsMultiline = true });

                using (var modal = new SimpleFormModal("Request Tool / Equipment", "Submit Request", fields, async v =>
                {
                    int? jobId = null;
                    int parsedJob;
                    if (!string.IsNullOrWhiteSpace(v["RepairJobId"]) && int.TryParse(v["RepairJobId"], out parsedJob))
                        jobId = parsedJob;

                    int? requesterId = null;
                    int parsedEmp;
                    if (v.ContainsKey("RequestedByEmployeeId") && int.TryParse(v["RequestedByEmployeeId"], out parsedEmp))
                        requesterId = parsedEmp;

                    await _apiClient.PostJsonAsync<object, EquipmentRequestDto>("api/equipment-requests", new
                    {
                        BranchId = int.Parse(v["BranchId"]),
                        RequestedByEmployeeId = requesterId,
                        EquipmentId = int.Parse(v["EquipmentId"]),
                        Quantity = int.Parse(v["Quantity"]),
                        RepairJobId = jobId,
                        Purpose = string.IsNullOrWhiteSpace(v["Purpose"]) ? null : v["Purpose"].Trim()
                    });
                }, 520, canPickEmployee ? 540 : 480))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _notify?.Invoke("Tool request submitted (Pending approval).", ToastLevel.Success);
                        _reqPage = 1;
                        await RefreshRequestsAsync();
                    }
                }
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnApproveRequest_Click(object sender, EventArgs e)
        {
            EquipmentRequestDto req = SelectedRequest;
            if (req == null) return;
            try
            {
                await _apiClient.PostEmptyAsync("api/equipment-requests/" + req.Id + "/approve");
                _notify?.Invoke("Tool request approved and issued. Available stock updated.", ToastLevel.Success);
                await RefreshRequestsAsync();
                await RefreshInventoryAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnSubmitReturn_Click(object sender, EventArgs e)
        {
            EquipmentRequestDto req = SelectedRequest;
            if (req == null) return;
            try
            {
                await _apiClient.PostEmptyAsync("api/equipment-requests/" + req.Id + "/submit-return");
                _notify?.Invoke("Tool marked as returned for Manager/Owner inspection.", ToastLevel.Success);
                await RefreshRequestsAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnReturnTool_Click(object sender, EventArgs e)
        {
            EquipmentRequestDto req = SelectedRequest;
            if (req == null) return;

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec
                {
                    Key = "Condition",
                    Label = "Inspected Tool Condition *",
                    Options = new[] { "Good", "Needs Maintenance", "Damaged" },
                    InitialValue = "Good",
                    Required = true
                },
                new ModalFieldSpec
                {
                    Key = "Remarks",
                    Label = "Inspection / Issue Remarks (Required if Damaged or Needs Maintenance)",
                    IsMultiline = true
                }
            };

            using (var modal = new SimpleFormModal("Verify Tool Return - " + req.RequestNumber, "Confirm Return", fields, async v =>
            {
                string cond = v["Condition"];
                string rem = (v["Remarks"] ?? string.Empty).Trim();
                if (!string.Equals(cond, "Good", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(rem))
                    throw new InvalidOperationException("Please enter a reason/remarks explaining the tool issue.");

                await _apiClient.PostJsonAsync<object, object>("api/equipment-requests/" + req.Id + "/return", new
                {
                    Condition = cond,
                    Remarks = string.IsNullOrWhiteSpace(rem) ? null : rem
                });
            }, 500, 340))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Tool return verified and inventory updated.", ToastLevel.Success);
                    await RefreshRequestsAsync();
                    await RefreshInventoryAsync();
                }
            }
        }
    }
}
