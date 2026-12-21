using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.DTOs.Platform;
using AutoResync.Controls.Modals;
using AutoResync.Helpers.Dialogs;
using AutoResync.Themes;
using AutoResync.Controls.Shared;

namespace AutoResync.Views.Platform.Tenants
{
    public partial class TenantListView : UserControl, IModuleView
    {
        private const int PageSize = 15;

        private readonly TenantsApiClient _tenantsClient;
        private readonly Action<string, ToastLevel> _notify;
        private List<TenantListItemDto> _currentItems = new List<TenantListItemDto>();
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public TenantListView()
        {
            InitializeComponent();
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            ConfigureGridColumns();
            AddCloudDatabaseButton();
        }

        private void AddCloudDatabaseButton()
        {
            var button = new Button
            {
                Text = "Cloud DB",
                AutoSize = true,
                Height = 30,
                Margin = new Padding(0, 8, 8, 0),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(224, 230, 237);
            button.Click += async (s, e) => await ConfigureCloudDatabaseAsync();
            flpActions.Controls.Add(button);
        }

        private async Task ConfigureCloudDatabaseAsync()
        {
            var item = SelectedItem;
            if (item == null || _tenantsClient == null) return;

            TenantCloudDatabaseConfigDto existing = null;
            try
            {
                existing = await _tenantsClient.GetCloudDatabaseAsync(item.Id);
            }
            catch
            {
                // Older API builds without GET cloud-database fall back to blank defaults.
            }

            bool hasConfig = existing != null && existing.IsConfigured;
            string statusText = hasConfig
                ? string.Format("{0}  |  Host: {1}  |  Schema: {2}",
                    existing.IsProvisioned ? "Provisioned" : "Configured (Pending Migration)",
                    string.IsNullOrWhiteSpace(existing.ServerHost) ? "-" : existing.ServerHost,
                    string.IsNullOrWhiteSpace(existing.CurrentSchemaVersion) ? "-" : existing.CurrentSchemaVersion)
                : "Not configured yet";

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec
                {
                    Key = "Status",
                    Label = "Current Cloud DB Status",
                    InitialValue = statusText,
                    IsReadOnly = true
                },
                new ModalFieldSpec
                {
                    Key = "DatabaseName",
                    Label = "Cloud Database Name",
                    InitialValue = hasConfig && !string.IsNullOrWhiteSpace(existing.DatabaseName)
                        ? existing.DatabaseName
                        : item.CompanyCode + "_Cloud",
                    Required = true
                },
                new ModalFieldSpec
                {
                    Key = "ConnectionString",
                    Label = "Cloud SQL Connection String",
                    InitialValue = hasConfig ? (existing.ConnectionString ?? string.Empty) : string.Empty,
                    Required = true,
                    IsMultiline = true
                }
            };

            using (var modal = new SimpleFormModal(
                "Configure Cloud Database - " + item.CompanyName,
                hasConfig ? "Update and Migrate" : "Configure and Migrate",
                fields,
                async values =>
                {
                    await _tenantsClient.ConfigureCloudDatabaseAsync(
                        item.Id,
                        new ConfigureTenantCloudDatabaseRequestDto
                        {
                            DatabaseName = values["DatabaseName"],
                            ConnectionString = values["ConnectionString"]
                        });
                },
                700,
                560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke(
                        "Cloud database configured and migrated successfully.",
                        ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        public TenantListView(TenantsApiClient tenantsClient, Action<string, ToastLevel> notify) : this()
        {
            _tenantsClient = tenantsClient;
            _notify = notify;
        }

        private TenantListItemDto SelectedItem
        {
            get
            {
                if (dgvTenants.SelectedRows.Count == 0) return null;
                return dgvTenants.SelectedRows[0].DataBoundItem as TenantListItemDto;
            }
        }

        private void ConfigureGridColumns()
        {
            dgvTenants.Columns.Clear();
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", FillWeight = 40 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Company Name", DataPropertyName = "CompanyName", FillWeight = 180 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Business Email", DataPropertyName = "BusinessEmail", FillWeight = 180 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Plan", DataPropertyName = "CurrentPlanName", FillWeight = 95 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Database", DataPropertyName = "ProvisionedDisplay", FillWeight = 95 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 95 });
            dgvTenants.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Created", DataPropertyName = "CreatedAt", FillWeight = 125 });
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _tenantsClient == null || _isLoading)
            {
                return;
            }

            _isLoading = true;
            lblError.Visible = false;
            try
            {
                bool includeArchived = cboRecordScope.SelectedIndex != 0;
                bool archivedOnly = cboRecordScope.SelectedIndex == 1;
                string status = cboStatus.SelectedItem != null ? cboStatus.SelectedItem.ToString() : "All";
                string search = (txtSearch.Text ?? string.Empty).Trim();

                PagedResultDto<TenantListItemDto> page = await _tenantsClient.GetTenantsAsync(
                    _currentPage, PageSize, search, status, includeArchived);

                List<TenantListItemDto> fetched = page != null && page.Items != null
                    ? page.Items
                    : new List<TenantListItemDto>();

                if (archivedOnly)
                {
                    _currentItems = fetched.FindAll(t => t.IsDeleted);
                    _totalCount = _currentItems.Count;
                }
                else
                {
                    _currentItems = fetched;
                    _totalCount = page != null ? page.TotalCount : 0;
                }

                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvTenants.DataSource = null;
                dgvTenants.DataSource = _currentItems;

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
            TenantListItemDto item = SelectedItem;
            bool hasSelection = item != null;
            bool isArchived = hasSelection && item.IsDeleted;

            btnEdit.Enabled = hasSelection && !isArchived;
            btnDeactivate.Enabled = hasSelection && !isArchived;
            btnRestore.Enabled = hasSelection && isArchived;
            btnRecoverOwner.Enabled = hasSelection && !isArchived;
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

        private async void cboStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e)
        {
            _currentPage = 1;
            await RefreshDataAsync();
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            if (_tenantsClient == null) return;
            using (var modal = new RegisterTenantForm(_tenantsClient))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Company created and provisioned successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            TenantListItemDto item = SelectedItem;
            if (item == null || _tenantsClient == null) return;

            try
            {
                TenantDetailDto detail = await _tenantsClient.GetByIdAsync(item.Id);
                using (var modal = new EditTenantForm(_tenantsClient, detail))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _notify?.Invoke("Company updated successfully.", ToastLevel.Success);
                        await RefreshDataAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            TenantListItemDto item = SelectedItem;
            if (item == null || _tenantsClient == null) return;

            using (var confirm = new SoftDeleteConfirmDialog(
                "Company",
                item.CompanyName,
                "Its operational database and historical records will be preserved and can be restored by a Super Admin."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }

            try
            {
                await _tenantsClient.SoftDeleteAsync(item.Id);
                _notify?.Invoke("Company moved to archived records.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            TenantListItemDto item = SelectedItem;
            if (item == null || _tenantsClient == null) return;

            try
            {
                await _tenantsClient.RestoreAsync(item.Id);
                _notify?.Invoke("Company restored successfully.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                _notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async void btnRecoverOwner_Click(object sender, EventArgs e)
        {
            TenantListItemDto item = SelectedItem;
            if (item == null || _tenantsClient == null) return;

            try
            {
                OwnerAccountInfoDto info = await _tenantsClient.GetOwnerAccountAsync(item.Id);
                using (var modal = new RecoverOwnerForm(_tenantsClient, info))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _notify?.Invoke("Owner account recovery saved successfully.", ToastLevel.Success);
                        await RefreshDataAsync();
                    }
                }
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

        private void dgvTenants_SelectionChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void dgvTenants_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvTenants.Rows.Count) return;

            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy");
                e.FormattingApplied = true;
            }

            var item = dgvTenants.Rows[e.RowIndex].DataBoundItem as TenantListItemDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 242, 242);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                if (dgvTenants.Columns[e.ColumnIndex].HeaderText == "Status")
                {
                    e.Value = "Archived";
                    e.CellStyle.Font = new Font(dgvTenants.Font, FontStyle.Bold);
                    e.FormattingApplied = true;
                }
            }
        }
    }
}
