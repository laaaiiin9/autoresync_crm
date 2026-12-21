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
#if NET
using AutoResync.Services.Local;
#endif

namespace AutoResync.Views.Tenant.Employees
{
    public partial class EmployeesPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<EmployeeDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        private static bool IsCallerOwner
        {
            get { return UserSession.Roles != null && UserSession.Roles.Any(r => string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase)); }
        }

        private static bool IsOwnAccount(EmployeeDto item)
        {
            if (item == null) return false;
            if (item.UserId.HasValue && item.UserId.Value == UserSession.UserId) return true;
            return !string.IsNullOrWhiteSpace(item.Email) && string.Equals(item.Email, UserSession.Email, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOwnerRow(EmployeeDto item)
        {
            if (item == null) return false;
            return string.Equals(item.RoleName, "Owner", StringComparison.OrdinalIgnoreCase) || string.Equals(item.Position, "Owner", StringComparison.OrdinalIgnoreCase);
        }

        public EmployeesPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboRole.Items.Count > 0) cboRole.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public EmployeesPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<EmployeeDto>(apiClient, "api/employees");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
            cboBranch.Visible = IsCallerOwner;
            btnRecoverAccount.Visible = IsCallerOwner;
        }

        private EmployeeDto SelectedItem
        {
            get { return dgvEmployees.SelectedRows.Count > 0 ? dgvEmployees.SelectedRows[0].DataBoundItem as EmployeeDto : null; }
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
                    try { foreach (LookupItem b in await _lookups.GetBranchesAsync()) cboBranch.Items.Add(b); }
                    catch { }
                }

                var extra = new Dictionary<string, string>();
                if (cboRole.SelectedIndex > 0) extra["roleName"] = cboRole.SelectedItem.ToString();
                LookupItem selBranch = cboBranch.SelectedItem as LookupItem;
                if (selBranch != null && !string.IsNullOrWhiteSpace(selBranch.Value)) extra["branchId"] = selBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<EmployeeDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                List<EmployeeDto> fetched = page != null && page.Items != null ? page.Items : new List<EmployeeDto>();
                List<EmployeeDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvEmployees.DataSource = null;
                dgvEmployees.DataSource = items;
                UpdatePagination(totalCount);
                UpdateActionButtons();
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoading = false; }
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
            EmployeeDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            bool isSelf = IsOwnAccount(item);
            bool blockedOwner = !IsCallerOwner && IsOwnerRow(item);

            btnEdit.Enabled = hasSel && !isArch && !isSelf && !blockedOwner;
            btnDeactivate.Enabled = hasSel && !isArch && !isSelf && !blockedOwner;
            btnRestore.Enabled = hasSel && isArch && !isSelf && !blockedOwner;
            btnRecoverAccount.Enabled = IsCallerOwner && hasSel && !isArch && !isSelf;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e)
        {
#if NET
            await LocalDatabaseBootstrapper.SyncEmployeesAsync(_apiClient);
#endif
            await RefreshDataAsync();
        }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvEmployees_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvEmployees_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvEmployees.Rows.Count) return;
            var item = dgvEmployees.Rows[e.RowIndex].DataBoundItem as EmployeeDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private static readonly string[] AssignableRoles = { "Manager", "Receptionist", "Mechanic" };

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            string[] roleOptions = AssignableRoles;
            var fields = new List<ModalFieldSpec>();
            if (IsCallerOwner) fields.Add(new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true });
            fields.AddRange(new[]
            {
                new ModalFieldSpec { Key = "FirstName", Label = "First Name", Required = true },
                new ModalFieldSpec { Key = "LastName", Label = "Last Name", Required = true },
                new ModalFieldSpec { Key = "Email", Label = "Email Address", Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "RoleName", Label = "Role", Options = roleOptions },
                new ModalFieldSpec { Key = "InitialPassword", Label = "Initial Password (min 8 chars)", Required = true, IsPassword = true }
            });

            int defaultBranchId = UserSession.AuthorizedBranchIds != null && UserSession.AuthorizedBranchIds.Count > 0
                ? UserSession.AuthorizedBranchIds[0]
                : (branches.Count > 0 ? int.Parse(branches[0].Value) : 1);

            using (var modal = new SimpleFormModal("Add Employee", "Save Employee", fields, async v =>
            {
                int branchId = IsCallerOwner ? int.Parse(v["BranchId"]) : defaultBranchId;
                string role = v["RoleName"];
                await _service.CreateAsync(new
                {
                    BranchId = branchId, EmployeeCode = "", FirstName = v["FirstName"], LastName = v["LastName"],
                    Email = v["Email"], ContactNumber = v["ContactNumber"], Position = role, Specialization = (string)null,
                    CreateUserAccount = true, RoleName = role, InitialPassword = v["InitialPassword"]
                });
            }, 520, 520))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
#if NET
                    await LocalDatabaseBootstrapper.SyncEmployeesAsync(_apiClient);
#endif
                    _notify?.Invoke("Employee created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            EmployeeDto item = SelectedItem;
            if (item == null || IsOwnAccount(item) || (!IsCallerOwner && IsOwnerRow(item))) return;
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            // Existing Owner accounts keep their Owner role (locked); everyone else can only be Manager, Receptionist, or Mechanic
            string[] roleOptions = IsOwnerRow(item) ? new[] { "Owner" } : AssignableRoles;
            var fields = new List<ModalFieldSpec>();
            if (IsCallerOwner) fields.Add(new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, InitialValue = item.BranchId.ToString(), Required = true });
            fields.AddRange(new[]
            {
                new ModalFieldSpec { Key = "FirstName", Label = "First Name", InitialValue = item.FirstName, Required = true },
                new ModalFieldSpec { Key = "LastName", Label = "Last Name", InitialValue = item.LastName, Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", InitialValue = item.ContactNumber, Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "RoleName", Label = "Role", InitialValue = string.IsNullOrWhiteSpace(item.RoleName) ? item.Position : item.RoleName, Options = roleOptions }
            });

            using (var modal = new SimpleFormModal("Edit Employee", "Save Changes", fields, async v =>
            {
                int branchId = IsCallerOwner ? int.Parse(v["BranchId"]) : item.BranchId;
                string role = v["RoleName"];
                await _service.UpdateAsync(item.Id, new
                {
                    BranchId = branchId, FirstName = v["FirstName"], LastName = v["LastName"],
                    ContactNumber = v["ContactNumber"], Position = role, RoleName = role, Specialization = (string)null, IsActive = item.IsActive
                });
            }, 500, 440))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
#if NET
                    await LocalDatabaseBootstrapper.SyncEmployeesAsync(_apiClient);
#endif
                    _notify?.Invoke("Employee updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            EmployeeDto item = SelectedItem;
            if (item == null || IsOwnAccount(item) || (!IsCallerOwner && IsOwnerRow(item))) return;
            using (var confirm = new SoftDeleteConfirmDialog("Employee", item.FullName, "Employee assignment history and audit logs will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try
            {
                await _service.SoftDeleteAsync(item.Id);
#if NET
                await LocalDatabaseBootstrapper.SyncEmployeesAsync(_apiClient);
#endif
                _notify?.Invoke("Employee archived.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            EmployeeDto item = SelectedItem;
            if (item == null) return;
            try
            {
                await _service.RestoreAsync(item.Id);
#if NET
                await LocalDatabaseBootstrapper.SyncEmployeesAsync(_apiClient);
#endif
                _notify?.Invoke("Employee restored.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRecoverAccount_Click(object sender, EventArgs e)
        {
            if (!IsCallerOwner || SelectedItem == null || IsOwnAccount(SelectedItem)) return;
            try
            {
                EmployeeAccountInfoDto info = await _apiClient.GetJsonAsync<EmployeeAccountInfoDto>("api/employees/" + SelectedItem.Id + "/account-info");
                if (!info.HasLoginAccount) { _notify?.Invoke("This employee does not have a login account.", ToastLevel.Warning); return; }

                var fields = new List<ModalFieldSpec>
                {
                    new ModalFieldSpec { Key = "CurrentEmail", Label = "Current Login Email (" + (info.IsLockedOut ? "Locked Out" : "Active") + ")", InitialValue = info.CurrentEmail, IsReadOnly = true },
                    new ModalFieldSpec { Key = "NewEmail", Label = "New Login Email (optional)" },
                    new ModalFieldSpec { Key = "NewPassword", Label = "New Password (optional, min 8 chars)", IsPassword = true }
                };

                using (var modal = new SimpleFormModal("Recover Employee Account - " + info.EmployeeFullName, "Save Recovery", fields, async v =>
                {
                    string email = (v["NewEmail"] ?? string.Empty).Trim();
                    string pass = v["NewPassword"] ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(pass))
                        throw new InvalidOperationException("Provide a new login email, a new password, or both.");
                    await _apiClient.PostJsonAsync<object, EmployeeAccountInfoDto>(
                        "api/employees/" + info.EmployeeId + "/recover-account",
                        new { NewEmail = string.IsNullOrWhiteSpace(email) ? null : email, NewPassword = string.IsNullOrWhiteSpace(pass) ? null : pass });
                }, 500, 380))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _notify?.Invoke("Employee account recovery saved successfully.", ToastLevel.Success);
                        await RefreshDataAsync();
                    }
                }
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
