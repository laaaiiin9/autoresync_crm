using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Models.Common;
using AutoResync.Models.PlatformUsers;
using AutoResync.Controls.Modals;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Session;
using AutoResync.Controls.Shared;

namespace AutoResync.Views.Platform.PlatformUsers
{
    public partial class PlatformUserListView : UserControl, IModuleView
    {
        private const int PageSize = 10;

        private readonly PlatformUsersApiClient _usersClient;
        private readonly Action<string, ToastLevel> _notify;
        private List<PlatformUserDto> _currentItems = new List<PlatformUserDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public PlatformUserListView()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
        }

        public PlatformUserListView(PlatformUsersApiClient usersClient, Action<string, ToastLevel> notify) : this()
        {
            _usersClient = usersClient;
            _notify = notify;
        }

        private PlatformUserDto SelectedItem
        {
            get
            {
                if (dgvUsers.SelectedRows.Count == 0) return null;
                return dgvUsers.SelectedRows[0].DataBoundItem as PlatformUserDto;
            }
        }

        private void ConfigureGridColumns()
        {
            dgvUsers.Columns.Clear();
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", FillWeight = 40 });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "FullName", FillWeight = 150 });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Email", DataPropertyName = "Email", FillWeight = 180 });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Role", DataPropertyName = "RoleName", FillWeight = 100 });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 90 });
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _usersClient == null || _isLoading)
            {
                return;
            }

            _isLoading = true;
            lblError.Visible = false;
            try
            {
                bool includeArchived = cboRecordScope.SelectedIndex != 0;
                bool archivedOnly = cboRecordScope.SelectedIndex == 1;
                string search = (txtSearch.Text ?? string.Empty).Trim();

                PagedResultDto<PlatformUserDto> page = await _usersClient.GetPagedAsync(
                    _currentPage, PageSize, search, includeArchived);

                List<PlatformUserDto> fetched = page != null && page.Items != null
                    ? page.Items
                    : new List<PlatformUserDto>();

                if (archivedOnly)
                {
                    _currentItems = fetched.FindAll(u => u.IsDeleted);
                    _totalCount = _currentItems.Count;
                }
                else
                {
                    _currentItems = fetched;
                    _totalCount = page != null ? page.TotalCount : 0;
                }

                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvUsers.DataSource = null;
                dgvUsers.DataSource = _currentItems;

                int start = _totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
                int end = Math.Min(_currentPage * PageSize, _totalCount);
                lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _totalCount);
                lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
                btnPrev.Enabled = _currentPage > 1;
                btnNext.Enabled = _currentPage < _totalPages;

                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                if (_notify != null) _notify.Invoke(ex.Message, ToastLevel.Error); else { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; }
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void UpdateActionButtons()
        {
            PlatformUserDto item = SelectedItem;
            bool hasSelection = item != null;
            bool isArchived = hasSelection && item.IsDeleted;
            bool isSelf = hasSelection && item.Id == UserSession.UserId;

            btnEdit.Enabled = hasSelection && !isArchived && !isSelf;
            btnDeactivate.Enabled = hasSelection && !isArchived && !isSelf;
            btnRestore.Enabled = hasSelection && isArchived;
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
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            if (_usersClient == null) return;
            using (var modal = new PlatformUserEditForm(_usersClient, null))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Platform User created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            PlatformUserDto item = SelectedItem;
            if (item == null || _usersClient == null) return;

            if (item.Id == UserSession.UserId)
            {
                _notify?.Invoke("You cannot edit or deactivate your own logged-in account.", ToastLevel.Warning);
                return;
            }

            using (var modal = new PlatformUserEditForm(_usersClient, item))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Platform User updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            PlatformUserDto item = SelectedItem;
            if (item == null || _usersClient == null) return;

            if (item.Id == UserSession.UserId)
            {
                _notify?.Invoke("You cannot deactivate your own logged-in account.", ToastLevel.Warning);
                return;
            }

            using (var confirm = new SoftDeleteConfirmDialog(
                "Platform User",
                item.Email,
                "Audit history for this platform administrator will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }

            try
            {
                await _usersClient.SoftDeleteAsync(item.Id);
                _notify?.Invoke("Platform User moved to archived records.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            PlatformUserDto item = SelectedItem;
            if (item == null || _usersClient == null) return;

            try
            {
                await _usersClient.RestoreAsync(item.Id);
                _notify?.Invoke("Platform User restored successfully.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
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

        private void dgvUsers_SelectionChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void dgvUsers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvUsers.Rows.Count) return;

            var item = dgvUsers.Rows[e.RowIndex].DataBoundItem as PlatformUserDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                if (dgvUsers.Columns[e.ColumnIndex].HeaderText == "Status")
                {
                    e.Value = "Archived";
                    e.CellStyle.Font = new Font(dgvUsers.Font, FontStyle.Bold);
                    e.FormattingApplied = true;
                }
            }
        }
    }
}
