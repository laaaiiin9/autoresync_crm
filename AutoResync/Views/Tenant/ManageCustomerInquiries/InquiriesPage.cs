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
#if NET
using AutoResync.Services.Local;
using AutoResync.Services.Sync;
#endif

namespace AutoResync.Views.Tenant.Inquiries
{
    public partial class InquiriesPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<InquiryDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
#if NET
        private readonly LocalCustomerStore _localStore;
#endif
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        public InquiriesPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            if (cboConverted.Items.Count > 0) cboConverted.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
        }

        public InquiriesPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<InquiryDto>(apiClient, "api/inquiries");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;
#if NET
            _localStore = new LocalCustomerStore();
#endif

            btnAdd.Visible = UserSession.HasPermission("inquiries.create");
            btnExistingCustomer.Visible = UserSession.HasPermission("inquiries.create");
            btnEdit.Visible = UserSession.HasPermission("inquiries.update");
            btnFollowUp.Visible = UserSession.HasPermission("inquiries.update");
            btnConvert.Visible = UserSession.HasPermission("customers.create");
            btnDeactivate.Visible = UserSession.HasPermission("inquiries.soft_delete");
            btnRestore.Visible = UserSession.HasPermission("inquiries.soft_delete");
            UpdateActionButtons();
        }

        private InquiryDto SelectedItem
        {
            get { return dgvInquiries.SelectedRows.Count > 0 ? dgvInquiries.SelectedRows[0].DataBoundItem as InquiryDto : null; }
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
                if (cboStatus.SelectedIndex > 0) extra["status"] = cboStatus.SelectedItem.ToString();
                if (cboConverted.SelectedIndex == 1) extra["isConverted"] = "false";
                else if (cboConverted.SelectedIndex == 2) extra["isConverted"] = "true";

                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                if (selectedBranch != null && !string.IsNullOrWhiteSpace(selectedBranch.Value)) extra["branchId"] = selectedBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<InquiryDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived, extra);
                List<InquiryDto> fetched = page != null && page.Items != null ? page.Items : new List<InquiryDto>();
                List<InquiryDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvInquiries.DataSource = null;
                dgvInquiries.DataSource = items;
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
            InquiryDto item = SelectedItem;
            bool hasRow = item != null;
            bool archived = hasRow && item.IsDeleted;
            btnEdit.Enabled = hasRow && !archived;
            btnDeactivate.Enabled = hasRow && !archived;
            btnRestore.Enabled = hasRow && archived;
            btnFollowUp.Enabled = hasRow && !archived;
            btnConvert.Enabled = hasRow && !archived && !item.CustomerId.HasValue;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvInquiries_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvInquiries_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvInquiries.Rows.Count) return;
            var item = dgvInquiries.Rows[e.RowIndex].DataBoundItem as InquiryDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.ForeColor = AppTheme.SecondaryText;
                e.CellStyle.BackColor = Color.FromArgb(248, 249, 250);
            }
        }

        private async void btnConvert_Click(object sender, EventArgs e)
        {
            InquiryDto item = SelectedItem;
            if (item == null || item.CustomerId.HasValue) return;

#if NET
            try
            {
                LocalCustomerCreationResult local = await _localStore.ConvertInquiryToCustomerAsync(
                    item.SyncId,
                    item.BranchId,
                    item.ContactName,
                    item.ContactNumber,
                    item.ContactEmail,
                    string.Empty);

                if (local.Succeeded)
                {
                    try
                    {
                        await _apiClient.PostJsonAsync<object, object>(
                            "api/inquiries/" + item.Id + "/convert-to-customer",
                            new
                            {
                                CustomerSyncId = local.CustomerSyncId,
                                CustomerCode = local.CustomerCode
                            });
                        _notify?.Invoke(
                            "Customer saved locally and queued for synchronization.",
                            ToastLevel.Success);
                    }
                    catch (Exception apiEx)
                    {
                        _notify?.Invoke(
                            "Customer saved locally. Cloud conversion is queued and will retry when online. " + apiEx.Message,
                            ToastLevel.Warning);
                    }

                    CloudSyncManager.Current?.NotifyOutboxChanged();
                    await RefreshDataAsync();
                    return;
                }
            }
            catch
            {
                // Fall back to the existing API-only conversion.
            }
#endif

            try
            {
                await _service.PostActionAsync(item.Id + "/convert-to-customer");
                _notify?.Invoke("Inquiry converted into a customer and marked Resolved.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnFollowUp_Click(object sender, EventArgs e)
        {
            if (SelectedItem == null || SelectedItem.IsDeleted) return;
            string[] statuses = { "1 - New", "2 - InProgress", "3 - Resolved", "4 - Closed" };
            string defaultStatus = SelectedItem.Status == "New" ? "2 - InProgress" : SelectedItem.Status;
            string currentStatus = statuses[1];
            foreach (string s in statuses)
            {
                if (s.EndsWith(" " + defaultStatus, StringComparison.OrdinalIgnoreCase)) { currentStatus = s; break; }
            }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "Remarks", Label = "Follow-Up Notes *", Required = true, IsMultiline = true },
                new ModalFieldSpec { Key = "NextFollowUpDate", Label = "Next Follow-Up Date (YYYY-MM-DD, optional)", InitialValue = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd") },
                new ModalFieldSpec { Key = "Status", Label = "Updated Status", Options = statuses, InitialValue = currentStatus, Required = true }
            };

            using (var modal = new SimpleFormModal("Log Follow-Up - " + SelectedItem.ReferenceNumber, "Save Follow-Up", fields, async v =>
            {
                DateTime? nextDate = null;
                DateTime parsed;
                if (!string.IsNullOrWhiteSpace(v["NextFollowUpDate"]) && DateTime.TryParse(v["NextFollowUpDate"].Trim(), out parsed)) nextDate = parsed.Date;
                await _apiClient.PostJsonAsync<object, InquiryDto>(
                    "api/inquiries/" + SelectedItem.Id + "/follow-up",
                    new { Remarks = v["Remarks"], NextFollowUpDate = nextDate, Status = int.Parse(v["Status"].Substring(0, 1)) });
            }, 500, 420))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Follow-up logged successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnExistingCustomer_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            List<LookupItem> customers = await _lookups.GetCustomersAsync();
            if (customers.Count == 0) { _notify?.Invoke("No existing customers found yet. Use '+ New Customer' instead.", ToastLevel.Warning); return; }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "CustomerId", Label = "Existing Customer (Searchable)", LookupOptions = customers, Required = true },
                new ModalFieldSpec { Key = "Subject", Label = "Subject", Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", Required = true, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("New Inquiry (Existing Customer)", "Save Inquiry", fields, async v =>
            {
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), CustomerId = int.Parse(v["CustomerId"]), Subject = v["Subject"], Description = v["Description"], Status = 1 });
            }, 500, 460))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Existing customer inquiry created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            List<LookupItem> branches = await _lookups.GetBranchesAsync();
            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "BranchId", Label = "Branch", LookupOptions = branches, Required = true },
                new ModalFieldSpec { Key = "ContactName", Label = "Contact Name", Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "ContactEmail", Label = "Contact Email" },
                new ModalFieldSpec { Key = "Subject", Label = "Subject", Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", Required = true, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("New Inquiry", "Save Inquiry", fields, async v =>
            {
                await _service.CreateAsync(new { BranchId = int.Parse(v["BranchId"]), ContactName = v["ContactName"], ContactNumber = v["ContactNumber"], ContactEmail = string.IsNullOrWhiteSpace(v["ContactEmail"]) ? null : v["ContactEmail"], Subject = v["Subject"], Description = v["Description"], Status = 1 });
            }, 500, 520))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Inquiry created successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            InquiryDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            string[] statuses = { "1 - New", "2 - InProgress", "3 - Resolved", "4 - Closed" };
            string currentStatus = statuses[0];
            foreach (string s in statuses)
            {
                if (s.EndsWith(" " + item.Status, StringComparison.OrdinalIgnoreCase)) { currentStatus = s; break; }
            }

            var fields = new List<ModalFieldSpec>
            {
                new ModalFieldSpec { Key = "ContactName", Label = "Contact Name", InitialValue = item.ContactName, Required = true },
                new ModalFieldSpec { Key = "ContactNumber", Label = "Contact Number", InitialValue = item.ContactNumber, Required = true, IsPhone = true },
                new ModalFieldSpec { Key = "Subject", Label = "Subject", InitialValue = item.Subject, Required = true },
                new ModalFieldSpec { Key = "Description", Label = "Description", InitialValue = item.Description, Required = true, IsMultiline = true },
                new ModalFieldSpec { Key = "Status", Label = "Status", InitialValue = currentStatus, Options = statuses },
                new ModalFieldSpec { Key = "Remarks", Label = "Remarks", InitialValue = item.Remarks, IsMultiline = true }
            };

            using (var modal = new SimpleFormModal("Edit Inquiry", "Save Changes", fields, async v =>
            {
                int statusNum = int.Parse(v["Status"].Split('-')[0].Trim());
                await _service.UpdateAsync(item.Id, new { BranchId = item.BranchId, CustomerId = item.CustomerId, ContactName = v["ContactName"], ContactNumber = v["ContactNumber"], ContactEmail = item.ContactEmail, Subject = v["Subject"], Description = v["Description"], Status = statusNum, Remarks = v["Remarks"] });
            }, 500, 560))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Inquiry updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            InquiryDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var confirm = new SoftDeleteConfirmDialog("Inquiry", item.ReferenceNumber, "Inquiry history will be preserved in archived records."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Inquiry archived successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            InquiryDto item = SelectedItem;
            if (item == null || !item.IsDeleted) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Inquiry restored successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }
}
