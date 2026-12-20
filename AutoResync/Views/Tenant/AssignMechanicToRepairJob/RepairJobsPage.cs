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
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
#if NET
using AutoResync.Services.Local;
#endif
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.RepairJobs
{
    public partial class RepairJobsPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<RepairJobDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
#if NET
        private readonly LocalRepairJobStore _localStore;
#endif
        private bool _filtersLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;
        private bool _isLoadingMech;
        private BiChartCard _mechChartCard;

        public RepairJobsPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
            cboMechanic.Items.Add(new LookupItem { Value = string.Empty, Label = "All Mechanics" });
            cboMechanic.SelectedIndex = 0;
        }

        public RepairJobsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<RepairJobDto>(apiClient, "api/repair-jobs");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
#if NET
            _localStore = new LocalRepairJobStore();
#endif

            btnAdd.Visible = UserSession.HasPermission("repairjobs.create");
            btnEdit.Visible = UserSession.HasPermission("repairjobs.update");
            btnDeactivate.Visible = UserSession.HasPermission("repairjobs.soft_delete");
            btnRestore.Visible = UserSession.HasPermission("repairjobs.soft_delete");
            btnUpdateStatus.Visible = UserSession.HasPermission("repairjobs.update_status");
            btnAddService.Visible = UserSession.HasPermission("repairjobs.update");
            btnAssignMechanic.Visible = UserSession.HasPermission("repairjobs.assign");
            btnApplyDiscount.Visible = !UserSession.IsStarterPlan && UserSession.HasPermission("loyalty.manage");

            bool isMechanicOnly = UserSession.Roles != null
                && UserSession.Roles.Any(r => string.Equals(r, "Mechanic", StringComparison.OrdinalIgnoreCase))
                && !UserSession.Roles.Any(r =>
                    string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Receptionist", StringComparison.OrdinalIgnoreCase));
            if (isMechanicOnly)
            {
                cboMechanic.Visible = false;
            }

            UpdateActionButtons();

            _mechChartCard = new BiChartCard { Dock = DockStyle.Fill, Margin = new Padding(0) };
            pnlMechChartHost.Controls.Add(_mechChartCard);
        }

        private RepairJobDto SelectedItem
        {
            get { return dgvRepairJobs.SelectedRows.Count > 0 ? dgvRepairJobs.SelectedRows[0].DataBoundItem as RepairJobDto : null; }
        }

        private bool IncludeArchived { get { return cboRecordScope.SelectedIndex != 0; } }
        private bool ShowArchivedOnly { get { return cboRecordScope.SelectedIndex == 1; } }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return;
            await RefreshJobsAsync();
            if (tabControl.SelectedTab == tabMechanicPerf)
            {
                await RefreshMechanicPerformanceAsync();
            }
        }

        private async Task RefreshJobsAsync()
        {
            if (_service == null || _isLoading) return;
            _isLoading = true;
            ShowError(null);
            try
            {
                if (!_filtersLoaded)
                {
                    _filtersLoaded = true;
                    try
                    {
                        foreach (LookupItem b in await _lookups.GetBranchesAsync()) cboBranch.Items.Add(b);
                        foreach (LookupItem m in await _lookups.GetMechanicsAsync()) cboMechanic.Items.Add(m);
                    }
                    catch { }
                }

                var extra = new Dictionary<string, string>();
                if (cboStatus.SelectedIndex > 0) extra["status"] = cboStatus.SelectedItem.ToString();
                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                if (selectedBranch != null && !string.IsNullOrWhiteSpace(selectedBranch.Value)) extra["branchId"] = selectedBranch.Value;
                LookupItem selectedMechanic = cboMechanic.SelectedItem as LookupItem;
                if (selectedMechanic != null && !string.IsNullOrWhiteSpace(selectedMechanic.Value)) extra["mechanicEmployeeId"] = selectedMechanic.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
#if NET
                LookupItem localBranch = cboBranch.SelectedItem as LookupItem;
                int? localBranchId = localBranch != null && int.TryParse(localBranch.Value, out int parsedBranch)
                    ? parsedBranch
                    : (int?)null;
                PagedResultDto<RepairJobDto> localPage = await _localStore.TryGetPagedAsync(
                    _currentPage, PageSize, search, IncludeArchived, localBranchId);
                bool preferLocal = localPage != null && (localPage.TotalCount > 0 || UserSession.IsOfflineMode || (AutoResync.Services.Sync.CloudSyncManager.Current != null && !AutoResync.Services.Sync.CloudSyncManager.Current.IsOnline));
                if (preferLocal)
                {
                    BindLocalRepairJobs(localPage);
                    return;
                }
#endif
                PagedResultDto<RepairJobDto> page;
                try
                {
                    page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                }
                catch (System.Net.Http.HttpRequestException)
                {
#if NET
                    if (localPage != null)
                    {
                        BindLocalRepairJobs(localPage);
                        return;
                    }
#endif
                    throw;
                }
                List<RepairJobDto> fetched = page != null && page.Items != null ? page.Items : new List<RepairJobDto>();
                List<RepairJobDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvRepairJobs.DataSource = null;
                dgvRepairJobs.DataSource = items;
                UpdatePagination(totalCount);
                UpdateActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoading = false; }
        }

        private void BindLocalRepairJobs(PagedResultDto<RepairJobDto> localPage)
        {
            List<RepairJobDto> localFetched = localPage.Items ?? new List<RepairJobDto>();
            List<RepairJobDto> localItems = ShowArchivedOnly
                ? localFetched.FindAll(x => x.IsDeleted)
                : localFetched;
            int localTotal = ShowArchivedOnly ? localItems.Count : localPage.TotalCount;
            _totalPages = localPage.TotalPages > 0 ? localPage.TotalPages : 1;
            dgvRepairJobs.DataSource = null;
            dgvRepairJobs.DataSource = localItems;
            UpdatePagination(localTotal);
            UpdateActionButtons();
        }

        private async Task RefreshMechanicPerformanceAsync()
        {
            if (_apiClient == null || _isLoadingMech) return;
            _isLoadingMech = true;
            try
            {
                List<MechanicWorkloadDetailDto> mechanics = await _apiClient.GetJsonAsync<List<MechanicWorkloadDetailDto>>("api/mechanics/workload")
                    ?? new List<MechanicWorkloadDetailDto>();

                dgvMechanicPerf.DataSource = null;
                dgvMechanicPerf.DataSource = mechanics;
                lblMechSummary.Text = string.Format("Mechanic Performance ({0} mechanics tracked)", mechanics.Count);

                if (_mechChartCard != null)
                {
                    var chartData = new BiChartResponseDto
                    {
                        Title = "Mechanic Performance Overview",
                        Subtitle = "Completed vs. Active Repair Jobs per Mechanic",
                        PrimarySeriesName = "Completed Jobs",
                        SecondarySeriesName = "Active Jobs",
                        Points = mechanics.Select(m => new ChartPointDto
                        {
                            Label = string.IsNullOrWhiteSpace(m.FullName) ? ("Mechanic #" + m.EmployeeId) : m.FullName,
                            Value = m.CompletedJobs,
                            SecondaryValue = m.ActiveAssignedJobs
                        }).ToList()
                    };
                    _mechChartCard.RenderChart(chartData, SeriesChartType.Bar);
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                _isLoadingMech = false;
            }
        }

        private async void tabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
            if (tabControl.SelectedTab == tabMechanicPerf)
            {
                await RefreshMechanicPerformanceAsync();
            }
        }

        private async void btnRefreshMech_Click(object sender, EventArgs e)
        {
            await RefreshMechanicPerformanceAsync();
        }

        private void dgvMechanicPerf_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value == null) return;
            string col = dgvMechanicPerf.Columns[e.ColumnIndex].HeaderText;
            string text = e.Value.ToString();

            if (col == "Performance")
            {
                if (text.StartsWith("Top Performer")) { e.CellStyle.ForeColor = Theme.Success; e.CellStyle.Font = Theme.BodyBoldFont; }
                else if (text.StartsWith("Good")) { e.CellStyle.ForeColor = Theme.TealDeep; e.CellStyle.Font = Theme.BodyBoldFont; }
                else if (text.StartsWith("Needs Attention")) { e.CellStyle.ForeColor = Theme.Danger; e.CellStyle.Font = Theme.BodyBoldFont; }
            }
            else if (col == "Availability")
            {
                if (text == "Available") { e.CellStyle.ForeColor = Theme.Success; e.CellStyle.Font = Theme.BodyBoldFont; }
                else if (text == "Busy") { e.CellStyle.ForeColor = Theme.Danger; e.CellStyle.Font = Theme.BodyBoldFont; }
            }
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
            RepairJobDto item = SelectedItem;
            bool hasRow = item != null;
            bool archived = hasRow && item.IsDeleted;
            bool isClosed = hasRow && (string.Equals(item.Status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                                       string.Equals(item.Status, "Cancelled", StringComparison.OrdinalIgnoreCase));
            bool hasAssignedMechanic = hasRow &&
                                       !string.IsNullOrWhiteSpace(item.AssignedMechanicName) &&
                                       !string.Equals(item.AssignedMechanicName, "Unassigned", StringComparison.OrdinalIgnoreCase);

            btnEdit.Enabled = hasRow && !archived;
            btnDeactivate.Enabled = hasRow && !archived;
            btnRestore.Enabled = hasRow && archived;
            btnUpdateStatus.Enabled = hasRow && !archived;
            btnAddService.Enabled = hasRow && !archived && !isClosed;
            btnAssignMechanic.Enabled = hasRow && !archived && !isClosed;
            btnAssignMechanic.Text = hasAssignedMechanic ? "Reassign Mechanic" : "Assign Mechanic";
            btnAssignMechanic.Width = hasAssignedMechanic ? 134 : 120;
            btnApplyDiscount.Enabled = hasRow && !archived && !isClosed;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvRepairJobs_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvRepairJobs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvRepairJobs.Rows.Count) return;
            var item = dgvRepairJobs.Rows[e.RowIndex].DataBoundItem as RepairJobDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.ForeColor = AppTheme.SecondaryText;
                e.CellStyle.BackColor = Color.FromArgb(248, 249, 250);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            List<LookupItem> customers = await _lookups.GetCustomersAsync();
            List<LookupItem> vehicles = await _lookups.GetVehiclesAsync();
            if (customers.Count == 0 || vehicles.Count == 0) { _notify?.Invoke("Please add at least one customer and vehicle before creating a repair job.", ToastLevel.Warning); return; }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "CustomerId", Label = "Customer", LookupOptions = customers, Required = true },
                new ModalFieldSpec { Key = "VehicleId", Label = "Vehicle", LookupOptions = vehicles, Required = true },
                new ModalFieldSpec { Key = "ReportedIssue", Label = "Reported Issue", Required = true, IsMultiline = true },
                new ModalFieldSpec { Key = "InspectionNotes", Label = "Inspection Notes", IsMultiline = true },
                new ModalFieldSpec { Key = "EstimatedCost", Label = "Estimated Cost", InitialValue = "0", Required = true }
            };

            using (var modal = new SimpleFormModal("Create Repair Job", "Create Job", fields, async v =>
            {
#if NET
                if (await _localStore.CreateAsync(
                    int.Parse(v["BranchId"]),
                    int.Parse(v["CustomerId"]),
                    int.Parse(v["VehicleId"]),
                    v["ReportedIssue"],
                    v["InspectionNotes"],
                    decimal.Parse(v["EstimatedCost"])))
                {
                    _notify?.Invoke("Repair job saved locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), CustomerId = int.Parse(v["CustomerId"]), VehicleId = int.Parse(v["VehicleId"]), ReportedIssue = v["ReportedIssue"], InspectionNotes = string.IsNullOrWhiteSpace(v["InspectionNotes"]) ? null : v["InspectionNotes"], EstimatedCost = decimal.Parse(v["EstimatedCost"]) });
            }, 520, 560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Repair job created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            RepairJobDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "ReportedIssue", Label = "Reported Issue", InitialValue = item.ReportedIssue, Required = true, IsMultiline = true },
                new ModalFieldSpec { Key = "InspectionNotes", Label = "Inspection Notes", InitialValue = item.InspectionNotes, IsMultiline = true },
                new ModalFieldSpec { Key = "EstimatedCost", Label = "Estimated Cost", InitialValue = item.EstimatedCost.ToString("0.00"), Required = true }
            };

            using (var modal = new SimpleFormModal("Edit Repair Job - " + item.JobNumber, "Save Changes", fields, async v =>
            {
#if NET
                if (await _localStore.UpdateAsync(
                    item.Id,
                    v["ReportedIssue"],
                    v["InspectionNotes"],
                    decimal.Parse(v["EstimatedCost"])))
                {
                    _notify?.Invoke("Repair job updated locally and queued for synchronization.", ToastLevel.Success);
                    return;
                }
#endif
                await _service.UpdateAsync(item.Id, new { ReportedIssue = v["ReportedIssue"], InspectionNotes = string.IsNullOrWhiteSpace(v["InspectionNotes"]) ? null : v["InspectionNotes"], EstimatedCost = decimal.Parse(v["EstimatedCost"]) });
            }, 500, 440))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Repair job updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnUpdateStatus_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;

            bool isMechanicOnly = UserSession.Roles != null
                && UserSession.Roles.Any(r => string.Equals(r, "Mechanic", StringComparison.OrdinalIgnoreCase))
                && !UserSession.Roles.Any(r =>
                    string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r, "Receptionist", StringComparison.OrdinalIgnoreCase));

            var allStatuses = new[]
            {
                (1, "1 - Pending"),
                (2, "2 - Assigned"),
                (3, "3 - InProgress"),
                (4, "4 - OnHold"),
                (5, "5 - AwaitingApproval"),
                (6, "6 - Completed"),
                (7, "7 - Cancelled")
            };

            int currentCode = 1;
            foreach (var st in allStatuses)
            {
                if (st.Item2.EndsWith(" " + SelectedItem.Status, StringComparison.OrdinalIgnoreCase))
                {
                    currentCode = st.Item1;
                    break;
                }
            }

            string[] statuses;
            if (isMechanicOnly)
            {
                // Mechanics can only transition forward among InProgress (3), OnHold (4), AwaitingApproval (5), Completed (6)
                statuses = allStatuses
                    .Where(st => st.Item1 >= 3 && st.Item1 <= 6 && st.Item1 >= currentCode)
                    .Select(st => st.Item2)
                    .ToArray();
                if (statuses.Length == 0)
                {
                    _notify?.Invoke("This repair job can no longer be updated by a mechanic.", ToastLevel.Warning);
                    return;
                }
            }
            else
            {
                statuses = allStatuses.Select(st => st.Item2).ToArray();
            }

            string initialStatus = statuses.FirstOrDefault(s => s.EndsWith(" " + SelectedItem.Status, StringComparison.OrdinalIgnoreCase)) ?? statuses[0];
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "NewStatus", Label = "New Status", InitialValue = initialStatus, Options = statuses, Required = true },
                new ModalFieldSpec { Key = "Remarks", Label = "Remarks (required for OnHold / AwaitingApproval)", IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Update Status - " + SelectedItem.JobNumber, "Update", fields, async v =>
            {
                int statusNum = int.Parse(v["NewStatus"].Split('-')[0].Trim());
                string remarks = (v["Remarks"] ?? string.Empty).Trim();
                if ((statusNum == 4 || statusNum == 5) && string.IsNullOrWhiteSpace(remarks))
                {
                    throw new InvalidOperationException("Please enter remarks explaining why this job is OnHold or AwaitingApproval.");
                }
                await _service.PostActionAsync(SelectedItem.Id + "/status", new { NewStatus = statusNum, Remarks = remarks });
            }, 480, 360))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Repair job status updated.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnAddService_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "ServiceCategory", Label = "Service Category", Options = new[] { "Engine", "Brakes", "Electrical", "Suspension", "Preventive Maintenance", "Body & Paint", "AC & Cooling" } },
                new ModalFieldSpec { Key = "ServiceName", Label = "Service Name", Required = true },
                new ModalFieldSpec { Key = "Quantity", Label = "Quantity", InitialValue = "1", Required = true },
                new ModalFieldSpec { Key = "UnitPrice", Label = "Unit Price", Required = true }
            };

            using (var modal = new SimpleFormModal("Add Repair Service - " + SelectedItem.JobNumber, "Add Service", fields, async v =>
            {
                await _service.PostActionAsync(SelectedItem.Id + "/services", new { ServiceCategory = v["ServiceCategory"], ServiceName = v["ServiceName"], Quantity = int.Parse(v["Quantity"]), UnitPrice = decimal.Parse(v["UnitPrice"]) });
            }, 460, 400))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Service added and job total recalculated.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnAssignMechanic_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null || SelectedItem.IsDeleted) return;
            List<MechanicWorkloadDetailDto> mechanics = await _apiClient.GetJsonAsync<List<MechanicWorkloadDetailDto>>("api/mechanics/workload");
            if (mechanics == null || mechanics.Count == 0) { _notify?.Invoke("No mechanics found. Add an employee with role 'Mechanic' first.", ToastLevel.Warning); return; }

            using (var modal = new AssignMechanicModal(SelectedItem.JobNumber, mechanics, async (mechanicId, notes) =>
            {
                await _service.PostActionAsync(SelectedItem.Id + "/assign", new { MechanicEmployeeId = mechanicId, Notes = notes });
            }))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Mechanic assigned.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnApplyDiscount_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null || SelectedItem.IsDeleted) return;
            try
            {
                JobDiscountEligibilityResponseDto info = await _apiClient.GetJsonAsync<JobDiscountEligibilityResponseDto>("api/retention/discounts/eligible-for-job/" + SelectedItem.Id);
                if (info == null || info.Promotions == null || info.Promotions.Count == 0) { _notify?.Invoke("No active, Owner-approved discount promotions are available.", ToastLevel.Warning); return; }
                using (var modal = new ApplyEligibleDiscountModal(_apiClient, info, _notify))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK) await RefreshDataAsync();
                }
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            RepairJobDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var confirm = new SoftDeleteConfirmDialog("Repair Job", item.JobNumber, "Repair status history and financial records will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Repair job archived successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            RepairJobDto item = SelectedItem;
            if (item == null || !item.IsDeleted) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Repair job restored successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private sealed class ApplyEligibleDiscountModal : BaseDialog
        {
            private readonly ApiClient _apiClient;
            private readonly JobDiscountEligibilityResponseDto _info;
            private readonly Action<string, ToastLevel> _notify;
            private readonly DataGridView _grid;
            private readonly TextBox _txtRemarks;

            public ApplyEligibleDiscountModal(ApiClient apiClient, JobDiscountEligibilityResponseDto info, Action<string, ToastLevel> notify)
                : base(
                    "Apply Eligible Discount - " + info.JobNumber,
                    "Apply discount",
                    string.Format("Customer: {0}  \u2022  Job Cost: \u20B1{1:N2}  \u2022  Completed Repairs: {2}  \u2022  Loyalty: {3} pts",
                        info.CustomerName, info.JobTotalCost, info.CompletedVisits, info.LoyaltyPointsBalance),
                    800,
                    580)
            {
                _apiClient = apiClient;
                _info = info;
                _notify = notify;

                _txtRemarks = new TextBox();
                _txtRemarks.TextChanged += (s, e) => MarkDirty();
                var remarksField = new FormField("Remarks (optional)", _txtRemarks, required: false, placeholder: "Optional note for applying this promotion");
                remarksField.Dock = DockStyle.Bottom;
                remarksField.Margin = new Padding(0, 12, 0, 0);

                _grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    RowHeadersVisible = false,
                    MultiSelect = false,
                    AutoGenerateColumns = false,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect
                };
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Code", DataPropertyName = "PromoCode", FillWeight = 75 });
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Promotion", DataPropertyName = "Name", FillWeight = 120 });
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Discount", DataPropertyName = "DiscountDisplay", FillWeight = 65 });
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Savings", DataPropertyName = "EstimatedDiscountDisplay", FillWeight = 72 });
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Eligibility", DataPropertyName = "StatusLabel", FillWeight = 92 });
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qualification Reason", DataPropertyName = "Reason", FillWeight = 210 });
                _grid.CellFormatting += (s, e) =>
                {
                    if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
                    var item = _grid.Rows[e.RowIndex].DataBoundItem as DiscountEligibilityItemDto;
                    if (item == null) return;
                    if (!item.IsEligible)
                    {
                        e.CellStyle.BackColor = Theme.ErrorBannerBg;
                        e.CellStyle.ForeColor = Theme.DialogError;
                    }
                    else if (_grid.Columns[e.ColumnIndex].DataPropertyName == "StatusLabel")
                    {
                        e.CellStyle.ForeColor = Theme.DialogSuccess;
                        e.CellStyle.Font = Theme.BodyBoldFont;
                    }
                };
                _grid.DataSource = info.Promotions;
                ThemeManager.StyleDataGridView(_grid);

                BodyPanel.AutoScroll = false;
                BodyPanel.Controls.Add(_grid);
                BodyPanel.Controls.Add(remarksField);
                ClearDirty();
            }

            protected override async Task<bool> OnSubmitAsync()
            {
                if (_grid.SelectedRows.Count == 0)
                {
                    ShowDialogError("Please select an eligible promotion to apply.");
                    return false;
                }
                var selected = _grid.SelectedRows[0].DataBoundItem as DiscountEligibilityItemDto;
                if (selected == null)
                {
                    ShowDialogError("Please select a promotion.");
                    return false;
                }
                if (!selected.IsEligible)
                {
                    ShowDialogError("This customer does not qualify for '" + selected.PromoCode + "': " + selected.Reason);
                    return false;
                }
                ApplyDiscountResponseDto res = await _apiClient.PostJsonAsync<object, ApplyDiscountResponseDto>(
                    "api/retention/discounts/" + selected.DiscountId + "/apply",
                    new { RepairJobId = _info.RepairJobId, Remarks = (_txtRemarks.Text ?? string.Empty).Trim() });
                _notify?.Invoke(string.Format("Applied {0} (-\u20B1{1:N2}) to {2}. Updated total: \u20B1{3:N2}.", res.PromoCode, res.DiscountAmount, res.JobNumber, res.UpdatedTotalCost), ToastLevel.Success);
                return true;
            }
        }
    }
}
