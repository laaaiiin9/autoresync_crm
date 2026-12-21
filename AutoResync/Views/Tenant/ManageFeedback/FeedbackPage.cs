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
using AutoResync.Services.Tenant;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Feedback
{
    public partial class FeedbackPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly TenantCrudApiService<FeedbackDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private readonly bool _complaintsOnly;
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public FeedbackPage()
        {
            InitializeComponent();
            dgvFeedback.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colCreatedAt",
                HeaderText = "Created Date",
                DataPropertyName = "CreatedAt",
                FillWeight = 95F,
                ReadOnly = true
            });
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboRating.Items.Count > 0) cboRating.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public FeedbackPage(ApiClient apiClient, Action<string, ToastLevel> notify, bool complaintsOnly = false) : this()
        {
            _complaintsOnly = complaintsOnly;
            _service = new TenantCrudApiService<FeedbackDto>(apiClient, "api/feedback");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            if (_complaintsOnly)
            {
                lblTitle.Text = "Complaints";
                lblSubtitle.Text = "Track customer complaints, assign reviews, and document resolutions.";
                btnAdd.Text = "+ Add Complaint";
                cboRating.Visible = false;
                colRating.Visible = false;
            }
            UpdateActionButtons();
        }

        private FeedbackDto SelectedItem
        {
            get { return dgvFeedback.SelectedRows.Count > 0 ? dgvFeedback.SelectedRows[0].DataBoundItem as FeedbackDto : null; }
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

                var extra = new Dictionary<string, string> { { "isComplaint", _complaintsOnly ? "true" : "false" } };
                if (!_complaintsOnly && cboRating.SelectedIndex > 0) extra["rating"] = (6 - cboRating.SelectedIndex).ToString();
                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                if (selectedBranch != null && !string.IsNullOrWhiteSpace(selectedBranch.Value)) extra["branchId"] = selectedBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<FeedbackDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                List<FeedbackDto> fetched = page != null && page.Items != null ? page.Items : new List<FeedbackDto>();
                List<FeedbackDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvFeedback.DataSource = null;
                dgvFeedback.DataSource = items;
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
            FeedbackDto item = SelectedItem;
            bool hasRow = item != null;
            bool archived = hasRow && item.IsDeleted;
            btnEdit.Enabled = hasRow && !archived;
            btnDeactivate.Enabled = hasRow && !archived;
            btnRestore.Enabled = hasRow && archived;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvFeedback_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvFeedback_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvFeedback.Rows.Count) return;
            var item = dgvFeedback.Rows[e.RowIndex].DataBoundItem as FeedbackDto;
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
            if (customers.Count == 0) { _notify?.Invoke("Please add a customer first.", ToastLevel.Warning); return; }

            string[] categories = _complaintsOnly
                ? new[] { "Service Quality", "Billing Dispute", "Delay / Turnaround", "Vehicle Damage", "Staff Behavior" }
                : new[] { "Service Quality", "Staff Courtesy", "Timeliness", "Pricing", "General" };

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "CustomerId", Label = "Customer", LookupOptions = customers, Required = true },
                new ModalFieldSpec { Key = "Category", Label = "Category", Options = categories }
            };
            if (!_complaintsOnly) fields.Add(new ModalFieldSpec { Key = "Rating", Label = "Rating (1-5)", InitialValue = "5" });
            fields.Add(new ModalFieldSpec { Key = "Subject", Label = "Subject", Required = true });
            fields.Add(new ModalFieldSpec { Key = "Comments", Label = _complaintsOnly ? "Complaint Details" : "Feedback Comments", Required = true, IsMultiline = true });

            using (var modal = new SimpleFormModal(_complaintsOnly ? "Log Complaint" : "Record Feedback", "Save", fields, async v =>
            {
                int? rating = null;
                int r;
                if (!_complaintsOnly && v.ContainsKey("Rating") && int.TryParse(v["Rating"], out r)) rating = r;
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), CustomerId = int.Parse(v["CustomerId"]), Category = v["Category"], IsComplaint = _complaintsOnly, Rating = rating, Subject = v["Subject"], Comments = v["Comments"], Status = 1 });
            }, 500, 520))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke((_complaintsOnly ? "Complaint" : "Feedback") + " recorded successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            FeedbackDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            string[] statuses = { "1 - Open", "2 - UnderReview", "3 - Resolved", "4 - Closed" };
            string currentStatus = statuses[0];
            foreach (string s in statuses) { if (s.EndsWith(" " + item.Status, StringComparison.OrdinalIgnoreCase)) { currentStatus = s; break; } }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Subject", Label = "Subject", InitialValue = item.Subject, Required = true },
                new ModalFieldSpec { Key = "Comments", Label = _complaintsOnly ? "Complaint Details" : "Comments", InitialValue = item.Comments, Required = true, IsMultiline = true },
                new ModalFieldSpec { Key = "Status", Label = "Status", InitialValue = currentStatus, Options = statuses },
                new ModalFieldSpec { Key = "ResolutionNotes", Label = "Resolution Notes", InitialValue = item.ResolutionNotes, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal((_complaintsOnly ? "Update Complaint - " : "Update Feedback - ") + item.ReferenceNumber, "Save Changes", fields, async v =>
            {
                int status = int.Parse(v["Status"].Split('-')[0].Trim());
                await _service.UpdateAsync(item.Id, new { BranchId = item.BranchId, CustomerId = item.CustomerId, Category = item.Category, IsComplaint = _complaintsOnly, Rating = item.Rating, Subject = v["Subject"], Comments = v["Comments"], Status = status, ResolutionNotes = v["ResolutionNotes"] });
            }, 500, 500))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke((_complaintsOnly ? "Complaint" : "Feedback") + " updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            FeedbackDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var confirm = new SoftDeleteConfirmDialog(_complaintsOnly ? "Complaint" : "Feedback", item.ReferenceNumber, "Historical records will be preserved in archived history."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Record archived successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            FeedbackDto item = SelectedItem;
            if (item == null || !item.IsDeleted) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Record restored successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
