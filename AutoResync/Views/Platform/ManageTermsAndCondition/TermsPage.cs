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

namespace AutoResync.Views.Platform.Terms
{
    public partial class TermsPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly TenantCrudApiService<TermsVersionDto> _service;
        private readonly Action<string, ToastLevel> _notify;
        private List<TermsVersionDto> _currentItems = new List<TermsVersionDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public TermsPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
        }

        public TermsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<TermsVersionDto>(apiClient, "api/platform/terms");
            _notify = notify;
        }

        private TermsVersionDto SelectedItem
        {
            get { return dgvItems.SelectedRows.Count > 0 ? dgvItems.SelectedRows[0].DataBoundItem as TermsVersionDto : null; }
        }

        private void ConfigureGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Version", DataPropertyName = "VersionNumber", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Title", DataPropertyName = "Title", FillWeight = 180 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "State", DataPropertyName = "StateLabel", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Acceptances", DataPropertyName = "AcceptanceCount", FillWeight = 85 });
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
                PagedResultDto<TermsVersionDto> page = await _service.GetPagedAsync(_currentPage, PageSize, (txtSearch.Text ?? string.Empty).Trim(), includeArchived);
                List<TermsVersionDto> fetched = page != null && page.Items != null ? page.Items : new List<TermsVersionDto>();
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
            TermsVersionDto item = SelectedItem;
            bool hasSel = item != null;
            bool isArch = hasSel && item.IsDeleted;
            btnEdit.Enabled = hasSel && !isArch;
            btnDeactivate.Enabled = hasSel && !isArch;
            btnRestore.Enabled = hasSel && isArch;
            btnPublish.Enabled = hasSel && !isArch && !item.IsPublished;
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
                new ModalFieldSpec { Key = "VersionNumber", Label = "Version Number (e.g. v1.0)", Required = true },
                new ModalFieldSpec { Key = "Title", Label = "Title", Required = true },
                new ModalFieldSpec { Key = "Content", Label = "Terms Content", Required = true, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("New Terms Draft", "Save Draft", fields, async v =>
            {
                await _service.CreateAsync(new { VersionNumber = v["VersionNumber"], Title = v["Title"], Content = v["Content"] });
            }, 520, 420))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Terms version created.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            TermsVersionDto item = SelectedItem;
            if (item == null) return;
            if (item.IsPublished)
            {
                _notify?.Invoke("Published versions are immutable. Create a new draft version instead.", ToastLevel.Warning);
                return;
            }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "VersionNumber", Label = "Version Number", InitialValue = item.VersionNumber, Required = true },
                new ModalFieldSpec { Key = "Title", Label = "Title", InitialValue = item.Title, Required = true },
                new ModalFieldSpec { Key = "Content", Label = "Terms Content", InitialValue = item.Content, Required = true, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Edit Terms Draft", "Save Changes", fields, async v =>
            {
                await _service.UpdateAsync(item.Id, new { VersionNumber = v["VersionNumber"], Title = v["Title"], Content = v["Content"] });
            }, 520, 420))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Terms version updated.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnPublish_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            try
            {
                await _service.PostActionAsync(SelectedItem.Id + "/publish");
                _notify?.Invoke("Terms version published (now immutable).", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            using (var confirm = new SoftDeleteConfirmDialog("Terms Version", SelectedItem.VersionNumber + " - " + SelectedItem.Title, "Tenant acceptance history for this version will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(SelectedItem.Id); _notify?.Invoke("Terms version archived.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null) return;
            try { await _service.RestoreAsync(SelectedItem.Id); _notify?.Invoke("Terms version restored.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvItems.Rows.Count) return;
            var item = dgvItems.Rows[e.RowIndex].DataBoundItem as TermsVersionDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }
    }
}
