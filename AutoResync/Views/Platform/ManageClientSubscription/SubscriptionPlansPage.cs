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
using AutoResync.Services.Tenant;

namespace AutoResync.Views.Platform.Subscriptions
{
    public partial class SubscriptionPlansPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly TenantCrudApiService<SubscriptionPlanDto> _service;
        private readonly Action<string, ToastLevel> _notify;
        private List<SubscriptionPlanDto> _currentItems = new List<SubscriptionPlanDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public SubscriptionPlansPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
        }

        public SubscriptionPlansPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<SubscriptionPlanDto>(apiClient, "api/platform/subscription-plans");
            _notify = notify;
        }

        private SubscriptionPlanDto SelectedItem
        {
            get { return dgvItems.SelectedRows.Count > 0 ? dgvItems.SelectedRows[0].DataBoundItem as SubscriptionPlanDto : null; }
        }

        private void ConfigureGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Plan Name", DataPropertyName = "Name", FillWeight = 150 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Monthly", DataPropertyName = "MonthlyPrice", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Quarterly", DataPropertyName = "QuarterlyPrice", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Yearly", DataPropertyName = "YearlyPrice", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Max Branches", DataPropertyName = "MaxBranches", FillWeight = 75 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Max Users", DataPropertyName = "MaxUsers", FillWeight = 70 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Included Features", DataPropertyName = "IncludedFeatures", FillWeight = 230 });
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
                PagedResultDto<SubscriptionPlanDto> page = await _service.GetPagedAsync(_currentPage, PageSize, (txtSearch.Text ?? string.Empty).Trim(), includeArchived);
                List<SubscriptionPlanDto> fetched = page != null && page.Items != null ? page.Items : new List<SubscriptionPlanDto>();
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
            SubscriptionPlanDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            btnEdit.Enabled = hasSel && !isArch;
            btnDeactivate.Enabled = hasSel && !isArch;
            btnRestore.Enabled = hasSel && isArch;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvItems_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Name", Label = "Plan Name", Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", IsMultiline = true },
                new ModalFieldSpec { Key = "MonthlyPrice", Label = "Monthly Price", InitialValue = "1499", Required = true },
                new ModalFieldSpec { Key = "QuarterlyPrice", Label = "Quarterly Price", InitialValue = "4199", Required = true },
                new ModalFieldSpec { Key = "YearlyPrice", Label = "Yearly Price", InitialValue = "14990", Required = true },
                new ModalFieldSpec { Key = "MaxBranches", Label = "Max Branches", InitialValue = "1", Required = true },
                new ModalFieldSpec { Key = "MaxUsers", Label = "Max Users", InitialValue = "10", Required = true }
            };

            using (var modal = new SimpleFormModal("Add Subscription Plan", "Save Plan", fields, async v =>
            {
                await _service.CreateAsync(new
                {
                    Name = v["Name"], Code = "", Description = v["Description"],
                    MonthlyPrice = decimal.Parse(v["MonthlyPrice"]), QuarterlyPrice = decimal.Parse(v["QuarterlyPrice"]), YearlyPrice = decimal.Parse(v["YearlyPrice"]),
                    MaxBranches = int.Parse(v["MaxBranches"]), MaxUsers = int.Parse(v["MaxUsers"]), IsActive = true
                });
            }, 500, 600))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Plan created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            SubscriptionPlanDto item = SelectedItem;
            if (item == null) return;
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Name", Label = "Plan Name", InitialValue = item.Name, Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", InitialValue = item.Description, IsMultiline = true },
                new ModalFieldSpec { Key = "MonthlyPrice", Label = "Monthly Price", InitialValue = item.MonthlyPrice.ToString("0.00"), Required = true },
                new ModalFieldSpec { Key = "QuarterlyPrice", Label = "Quarterly Price", InitialValue = item.QuarterlyPrice.ToString("0.00"), Required = true },
                new ModalFieldSpec { Key = "YearlyPrice", Label = "Yearly Price", InitialValue = item.YearlyPrice.ToString("0.00"), Required = true },
                new ModalFieldSpec { Key = "MaxBranches", Label = "Max Branches", InitialValue = item.MaxBranches.ToString(), Required = true },
                new ModalFieldSpec { Key = "MaxUsers", Label = "Max Users", InitialValue = item.MaxUsers.ToString(), Required = true }
            };

            using (var modal = new SimpleFormModal("Edit Plan - " + item.Name, "Save Changes", fields, async v =>
            {
                await _service.UpdateAsync(item.Id, new
                {
                    Name = v["Name"], Code = item.Code, Description = v["Description"],
                    MonthlyPrice = decimal.Parse(v["MonthlyPrice"]), QuarterlyPrice = decimal.Parse(v["QuarterlyPrice"]), YearlyPrice = decimal.Parse(v["YearlyPrice"]),
                    MaxBranches = int.Parse(v["MaxBranches"]), MaxUsers = int.Parse(v["MaxUsers"]), IsActive = item.IsActive
                });
            }, 500, 560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Plan updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            SubscriptionPlanDto item = SelectedItem;
            if (item == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Plan", item.Name, "Existing subscriptions referencing this plan will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Plan archived.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            SubscriptionPlanDto item = SelectedItem;
            if (item == null) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Plan restored.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvItems.Rows.Count) return;
            var item = dgvItems.Rows[e.RowIndex].DataBoundItem as SubscriptionPlanDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }
    }
}
