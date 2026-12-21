using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;

namespace AutoResync.Views.Tenant.AuditLogs
{
    public partial class TenantAuditLogsPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly ApiClient _apiClient;
        private readonly Action<string, ToastLevel> _notify;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public TenantAuditLogsPage()
        {
            InitializeComponent();
            colDate.HeaderText = "Created Date";
        }

        public TenantAuditLogsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _notify = notify;
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null || _isLoading) return;
            _isLoading = true;
            lblError.Visible = false;
            try
            {
                string search = (txtSearch.Text ?? string.Empty).Trim();
                string url = string.Format("api/audit-logs?pageNumber={0}&pageSize={1}", _currentPage, PageSize);
                if (!string.IsNullOrWhiteSpace(search))
                    url += "&search=" + Uri.EscapeDataString(search);

                PagedResultDto<TenantAuditLogItemDto> page = await _apiClient.GetJsonAsync<PagedResultDto<TenantAuditLogItemDto>>(url);
                List<TenantAuditLogItemDto> items = page != null && page.Items != null ? page.Items : new List<TenantAuditLogItemDto>();
                int totalCount = page != null ? page.TotalCount : 0;
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvLogs.DataSource = null;
                dgvLogs.DataSource = items;

                int start = totalCount == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
                int end = Math.Min(_currentPage * PageSize, totalCount);
                lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
                lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
                btnPrev.Enabled = _currentPage > 1;
                btnNext.Enabled = _currentPage < _totalPages;
            }
            catch (Exception ex)
            {
                if (_notify != null) _notify.Invoke(ex.Message, ToastLevel.Error);
                else { lblError.Text = "Error: " + ex.Message; lblError.Visible = true; }
            }
            finally { _isLoading = false; }
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }

        private void dgvLogs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt");
                e.FormattingApplied = true;
            }
        }
    }
}
