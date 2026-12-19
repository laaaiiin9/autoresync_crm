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
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Branches
{
    public partial class BranchesPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<BranchDto> _service;
        private readonly Action<string, ToastLevel> _notify;
        private BranchPlanLimitDto _planLimit;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public BranchesPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
        }

        public BranchesPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<BranchDto>(apiClient, "api/branches");
            _notify = notify;

            if (UserSession.IsStarterPlan)
            {
                btnDeactivate.Visible = false;
                btnRestore.Visible = false;
            }
        }

        private BranchDto SelectedItem
        {
            get { return dgvBranches.SelectedRows.Count > 0 ? dgvBranches.SelectedRows[0].DataBoundItem as BranchDto : null; }
        }

        private bool IncludeArchived
        {
            get { return cboRecordScope.SelectedIndex != 0; }
        }

        private bool ShowArchivedOnly
        {
            get { return cboRecordScope.SelectedIndex == 1; }
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _isLoading) return;
            _isLoading = true;
            ShowError(null);
            try
            {
                try
                {
                    _planLimit = await _apiClient.GetJsonAsync<BranchPlanLimitDto>("api/branches/plan-limit");
                    if (_planLimit != null)
                    {
                        lblPlanQuota.Text = string.Format("{0} Plan: {1} of {2} branch(es) used ({3} remaining)",
                            _planLimit.PlanName, _planLimit.CurrentActiveBranches, _planLimit.MaxBranches, _planLimit.RemainingBranches);
                        lblPlanQuota.ForeColor = _planLimit.CanAddMore ? AppTheme.Primary : AppTheme.Danger;
                        btnAdd.Enabled = _planLimit.CanAddMore;
                    }
                }
                catch { }

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<BranchDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived);
                List<BranchDto> fetched = page != null && page.Items != null ? page.Items : new List<BranchDto>();
                List<BranchDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvBranches.DataSource = null;
                dgvBranches.DataSource = items;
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
            BranchDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            bool isStarter = UserSession.IsStarterPlan;
            btnEdit.Enabled = hasSel && !isArch;
            btnDeactivate.Enabled = !isStarter && hasSel && !isArch;
            btnRestore.Enabled = !isStarter && hasSel && isArch;
        }

        private async void btnSearch_Click(object sender, EventArgs e)
        {
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _currentPage = 1;
                await RefreshDataAsync();
            }
        }

        private async void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return;
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private async void btnPrev_Click(object sender, EventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                await RefreshDataAsync();
            }
        }

        private async void btnNext_Click(object sender, EventArgs e)
        {
            if (_currentPage < _totalPages)
            {
                _currentPage++;
                await RefreshDataAsync();
            }
        }

        private void dgvBranches_SelectionChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void dgvBranches_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy");
                e.FormattingApplied = true;
            }
            if (e.RowIndex < 0 || e.RowIndex >= dgvBranches.Rows.Count) return;
            var item = dgvBranches.Rows[e.RowIndex].DataBoundItem as BranchDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            if (_planLimit != null && !_planLimit.CanAddMore)
            {
                _notify?.Invoke(string.Format("Branch limit reached ({0}/{1}) for your {2} plan.",
                    _planLimit.CurrentActiveBranches, _planLimit.MaxBranches, _planLimit.PlanName), ToastLevel.Warning);
                return;
            }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Name", Label = "Branch Name", Required = true },
                new ModalFieldSpec { Key = "Address", Label = "Address", Required = true, IsAddress = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "Email", Label = "Email" }
            };

            using (var modal = new SimpleFormModal("Add Branch", "Save Branch", fields, async v =>
            {
                await _service.CreateAsync(new { Name = v["Name"], Code = "", Address = v["Address"], ContactNumber = v["ContactNumber"], Email = string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"], IsActive = true });
            }, 500, 480))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Branch created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            BranchDto item = SelectedItem;
            if (item == null) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Name", Label = "Branch Name", InitialValue = item.Name, Required = true },
                new ModalFieldSpec { Key = "Address", Label = "Address", InitialValue = item.Address, Required = true, IsAddress = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", InitialValue = item.ContactNumber, Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "Email", Label = "Email", InitialValue = item.Email }
            };

            using (var modal = new SimpleFormModal("Edit Branch", "Save Changes", fields, async v =>
            {
                await _service.UpdateAsync(item.Id, new { Name = v["Name"], Code = item.Code, Address = v["Address"], ContactNumber = v["ContactNumber"], Email = string.IsNullOrWhiteSpace(v["Email"]) ? null : v["Email"], IsActive = item.IsActive });
            }, 500, 480))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Branch updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            BranchDto item = SelectedItem;
            if (item == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Branch", item.Name, "Branch repair history and financial records will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Branch archived.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            BranchDto item = SelectedItem;
            if (item == null) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Branch restored.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
