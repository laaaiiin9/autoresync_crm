using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Tenant;

namespace AutoResync.Views.Platform.AuditLogs
{
    public partial class PlatformSettingsPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly TenantCrudApiService<PlatformSettingDto> _service;
        private readonly Action<string, ToastLevel> _notify;
        private List<PlatformSettingDto> _currentItems = new List<PlatformSettingDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public PlatformSettingsPage()
        {
            InitializeComponent();
            ConfigureGridColumns();
        }

        public PlatformSettingsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<PlatformSettingDto>(apiClient, "api/platform/settings");
            _notify = notify;
        }

        private PlatformSettingDto SelectedItem
        {
            get { return dgvItems.SelectedRows.Count > 0 ? dgvItems.SelectedRows[0].DataBoundItem as PlatformSettingDto : null; }
        }

        private void ConfigureGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", DataPropertyName = "Category", FillWeight = 90 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Key", DataPropertyName = "SettingKey", FillWeight = 140 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Value", DataPropertyName = "SettingValue", FillWeight = 160 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Description", DataPropertyName = "Description", FillWeight = 180 });
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _isLoading) return;
            _isLoading = true;
            lblError.Visible = false;
            try
            {
                PagedResultDto<PlatformSettingDto> page = await _service.GetPagedAsync(_currentPage, PageSize, (txtSearch.Text ?? string.Empty).Trim(), false);
                _currentItems = page != null && page.Items != null ? page.Items : new List<PlatformSettingDto>();
                _totalCount = page != null ? page.TotalCount : 0;
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvItems.DataSource = null;
                dgvItems.DataSource = _currentItems;
                int start = _totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
                int end = Math.Min(_currentPage * PageSize, _totalCount);
                lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _totalCount);
                lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
                btnPrev.Enabled = _currentPage > 1;
                btnNext.Enabled = _currentPage < _totalPages;
                btnEdit.Enabled = SelectedItem != null;
            }
            catch (Exception ex) { if (_notify != null) _notify.Invoke(ex.Message, ToastLevel.Error); else { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; } }
            finally { _isLoading = false; }
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvItems_SelectionChanged(object sender, EventArgs e) { btnEdit.Enabled = SelectedItem != null; }

        private async void btnEdit_Click(object sender, EventArgs e) { if (SelectedItem != null) await ShowUpsertModalAsync(SelectedItem); }

        private async Task ShowUpsertModalAsync(PlatformSettingDto existing)
        {
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Category", Label = "Category", InitialValue = existing != null ? existing.Category : "General", Required = true },
                new ModalFieldSpec { Key = "SettingKey", Label = "Setting Key", InitialValue = existing != null ? existing.SettingKey : "", Required = true },
                new ModalFieldSpec { Key = "SettingValue", Label = "Setting Value", InitialValue = existing != null ? existing.SettingValue : "", Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", InitialValue = existing != null ? existing.Description : "" }
            };

            using (var modal = new SimpleFormModal(existing == null ? "Add Setting" : "Edit Setting", "Save", fields, async v =>
            {
                await _service.CreateAsync(new { Category = v["Category"], SettingKey = v["SettingKey"], SettingValue = v["SettingValue"], Description = v["Description"] });
            }, 480, 400))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Setting saved successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }
    }
}
