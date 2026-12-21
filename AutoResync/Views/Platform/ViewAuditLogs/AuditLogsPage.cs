using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Tenant;

namespace AutoResync.Views.Platform.AuditLogs
{
    public partial class AuditLogsPage : UserControl, IModuleView
    {
        private const int PageSize = 20;
        private readonly TenantCrudApiService<PlatformAuditLogDto> _service;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _isLoading;

        public AuditLogsPage()
        {
            InitializeComponent();
            ConfigureGridColumns();
        }

        public AuditLogsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _service = new TenantCrudApiService<PlatformAuditLogDto>(apiClient, "api/platform/audit-logs");
        }

        private void ConfigureGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Created Date", DataPropertyName = "OccurredAt", FillWeight = 115 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Actor", DataPropertyName = "ActorEmail", FillWeight = 130 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Action", DataPropertyName = "Action", FillWeight = 120 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entity", DataPropertyName = "EntityName", FillWeight = 85 });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Details", DataPropertyName = "Details", FillWeight = 220 });
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _isLoading) return;
            _isLoading = true;
            lblError.Visible = false;
            try
            {
                PagedResultDto<PlatformAuditLogDto> page = await _service.GetPagedAsync(_currentPage, PageSize, (txtSearch.Text ?? string.Empty).Trim(), false);
                List<PlatformAuditLogDto> items = page != null && page.Items != null ? page.Items : new List<PlatformAuditLogDto>();
                _totalCount = page != null ? page.TotalCount : 0;
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvItems.DataSource = null;
                dgvItems.DataSource = items;
                int start = _totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
                int end = Math.Min(_currentPage * PageSize, _totalCount);
                lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _totalCount);
                lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
                btnPrev.Enabled = _currentPage > 1;
                btnNext.Enabled = _currentPage < _totalPages;
            }
            catch (Exception ex) { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; }
            finally { _isLoading = false; }
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }

        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt");
                e.FormattingApplied = true;
            }
        }
    }
}
