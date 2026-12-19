using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
using AutoResync.Services.Validation;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Payments
{
    public partial class PaymentsPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<PaymentDto> _service;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private bool _branchesLoaded;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        private TabControl _tabControl;
        private TabPage _tabPayments;
        private TabPage _tabHistory;
        private TextBox _txtHistorySearch;
        private DataGridView _dgvHistory;
        private Label _lblHistoryCount;
        private Label _lblHistoryPageInfo;
        private Button _btnHistoryPrev;
        private Button _btnHistoryNext;
        private int _historyPage = 1;
        private int _historyTotalPages = 1;
        private bool _isLoadingHistory;

        public PaymentsPage()
        {
            InitializeComponent();
            if (!cboStatus.Items.Contains("Partial")) cboStatus.Items.Insert(Math.Min(2, cboStatus.Items.Count), "Partial");
            if (cboMethod.Items.Count > 0) cboMethod.SelectedIndex = 0;
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            cboBranch.Items.Add(new LookupItem { Value = string.Empty, Label = "All Branches" });
            cboBranch.SelectedIndex = 0;
            InitializeSalesHistoryTabs();
        }

        private void InitializeSalesHistoryTabs()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;

            _tabControl = new TabControl { Name = "tabPaymentsHost", Dock = DockStyle.Fill };
            _tabPayments = new TabPage("Payments") { BackColor = Theme.Surface, Padding = new Padding(8, 8, 8, 8) };
            _tabHistory = new TabPage("Sales History") { BackColor = Theme.Surface, Padding = new Padding(8, 8, 8, 8) };

            Controls.Remove(dgvPayments);
            Controls.Remove(flpActions);
            Controls.Remove(pnlToolbar);
            Controls.Remove(pnlPagination);

            _tabPayments.Controls.Add(dgvPayments);
            _tabPayments.Controls.Add(flpActions);
            _tabPayments.Controls.Add(pnlToolbar);
            _tabPayments.Controls.Add(pnlPagination);

            // Build Sales History tab
            var histToolbar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Theme.Surface, Padding = new Padding(12, 10, 12, 10) };
            _txtHistorySearch = new TextBox { Location = new Point(12, 12), Size = new Size(240, 26), BorderStyle = BorderStyle.FixedSingle };
            _txtHistorySearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _historyPage = 1; await RefreshSalesHistoryAsync(); } };
            var btnHistSearch = new Button { Name = "btnHistSearch", Text = "Search", Location = new Point(260, 10), Size = new Size(80, 30) };
            btnHistSearch.Click += async (s, e) => { _historyPage = 1; await RefreshSalesHistoryAsync(); };
            var btnHistRefresh = new Button { Name = "btnHistRefresh", Text = "Refresh", Location = new Point(348, 10), Size = new Size(84, 30) };
            btnHistRefresh.Click += async (s, e) => await RefreshSalesHistoryAsync();
            histToolbar.Controls.AddRange(new Control[] { _txtHistorySearch, btnHistSearch, btnHistRefresh });

            _dgvHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date", DataPropertyName = "EventDate", FillWeight = 115 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Event", DataPropertyName = "EventType", FillWeight = 110 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Reference", DataPropertyName = "ReferenceNumber", FillWeight = 115 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Job No.", DataPropertyName = "JobNumber", FillWeight = 100 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Customer", DataPropertyName = "CustomerName", FillWeight = 110 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Method", DataPropertyName = "PaymentMethod", FillWeight = 75 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Amount", DataPropertyName = "Amount", FillWeight = 85 });
            _dgvHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Details / Reason", DataPropertyName = "Details", FillWeight = 140 });
            _dgvHistory.CellFormatting += (s, e) =>
            {
                if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
                else if (e.Value is decimal dec) { e.Value = string.Format("\u20B1{0:N2}", dec); e.FormattingApplied = true; }
            };

            var histPager = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Theme.Surface, Padding = new Padding(14, 8, 14, 8) };
            _lblHistoryCount = new Label { Dock = DockStyle.Left, Width = 240, Text = "Showing 0 of 0", TextAlign = ContentAlignment.MiddleLeft };
            var flpHistPager = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
            _btnHistoryPrev = new Button { Name = "btnHistoryPrev", Text = "Previous", Size = new Size(80, 30), Enabled = false };
            _btnHistoryPrev.Click += async (s, e) => { if (_historyPage > 1) { _historyPage--; await RefreshSalesHistoryAsync(); } };
            _lblHistoryPageInfo = new Label { AutoSize = true, Text = "Page 1 of 1", Margin = new Padding(8, 6, 8, 0) };
            _btnHistoryNext = new Button { Name = "btnHistoryNext", Text = "Next", Size = new Size(74, 30), Enabled = false };
            _btnHistoryNext.Click += async (s, e) => { if (_historyPage < _historyTotalPages) { _historyPage++; await RefreshSalesHistoryAsync(); } };
            flpHistPager.Controls.AddRange(new Control[] { _btnHistoryPrev, _lblHistoryPageInfo, _btnHistoryNext });
            histPager.Controls.Add(flpHistPager);
            histPager.Controls.Add(_lblHistoryCount);

            _tabHistory.Controls.Add(_dgvHistory);
            _tabHistory.Controls.Add(histToolbar);
            _tabHistory.Controls.Add(histPager);

            _tabControl.TabPages.Add(_tabPayments);
            _tabControl.TabPages.Add(_tabHistory);
            _tabControl.SelectedIndexChanged += async (s, e) =>
            {
                if (_tabControl.SelectedTab == _tabHistory) await RefreshSalesHistoryAsync();
            };

            Controls.Add(_tabControl);
            _tabControl.BringToFront();
        }

        private async Task RefreshSalesHistoryAsync()
        {
            if (_apiClient == null || _isLoadingHistory) return;
            _isLoadingHistory = true;
            try
            {
                string search = (_txtHistorySearch != null ? _txtHistorySearch.Text : string.Empty).Trim();
                string url = string.Format("api/payments/history?pageNumber={0}&pageSize={1}", _historyPage, PageSize);
                if (!string.IsNullOrWhiteSpace(search)) url += "&search=" + Uri.EscapeDataString(search);

                PagedResultDto<SalesHistoryItemDto> page = await _apiClient.GetJsonAsync<PagedResultDto<SalesHistoryItemDto>>(url);
                List<SalesHistoryItemDto> items = page != null && page.Items != null ? page.Items : new List<SalesHistoryItemDto>();
                int totalCount = page != null ? page.TotalCount : 0;
                _historyTotalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                _dgvHistory.DataSource = null;
                _dgvHistory.DataSource = items;

                int start = totalCount == 0 ? 0 : ((_historyPage - 1) * PageSize) + 1;
                int end = Math.Min(_historyPage * PageSize, totalCount);
                _lblHistoryCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
                _lblHistoryPageInfo.Text = string.Format("Page {0} of {1}", _historyPage, _historyTotalPages);
                _btnHistoryPrev.Enabled = _historyPage > 1;
                _btnHistoryNext.Enabled = _historyPage < _historyTotalPages;
            }
            catch (Exception ex) { ShowError(ex.Message); }
            finally { _isLoadingHistory = false; }
        }

        public PaymentsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<PaymentDto>(apiClient, "api/payments");
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            btnAdd.Visible = UserSession.HasPermission("payments.create");
            bool canVoidOrRefund = UserSession.HasPermission("payments.void_or_refund");
            btnVoid.Visible = canVoidOrRefund;
            btnRefund.Visible = canVoidOrRefund;
            UpdateActionButtons();
        }

        private PaymentDto SelectedItem
        {
            get { return dgvPayments.SelectedRows.Count > 0 ? dgvPayments.SelectedRows[0].DataBoundItem as PaymentDto : null; }
        }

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
                if (cboMethod.SelectedIndex > 0) extra["method"] = cboMethod.SelectedItem.ToString();
                if (cboStatus.SelectedIndex > 0) extra["status"] = cboStatus.SelectedItem.ToString();
                LookupItem selectedBranch = cboBranch.SelectedItem as LookupItem;
                if (selectedBranch != null && !string.IsNullOrWhiteSpace(selectedBranch.Value)) extra["branchId"] = selectedBranch.Value;

                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<PaymentDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, false, extra);
                List<PaymentDto> items = page != null && page.Items != null ? page.Items : new List<PaymentDto>();
                int totalCount = page != null ? page.TotalCount : 0;
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvPayments.DataSource = null;
                dgvPayments.DataSource = items;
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
            bool hasRow = SelectedItem != null;
            btnVoid.Enabled = hasRow;
            btnRefund.Enabled = hasRow;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void Filter_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvPayments_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvPayments_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            else if (e.Value is decimal dec) { e.Value = string.Format("\u20B1{0:N2}", dec); e.FormattingApplied = true; }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null || _apiClient == null) return;
            try
            {
                PagedResultDto<RepairJobDto> jobsPage = await _apiClient.GetJsonAsync<PagedResultDto<RepairJobDto>>("api/repair-jobs?pageNumber=1&pageSize=200");
                PagedResultDto<PaymentDto> paysPage = await _apiClient.GetJsonAsync<PagedResultDto<PaymentDto>>("api/payments?pageNumber=1&pageSize=500");

                List<RepairJobDto> jobs = jobsPage != null && jobsPage.Items != null
                    ? jobsPage.Items.Where(j => !j.IsDeleted && !string.Equals(j.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList()
                    : new List<RepairJobDto>();

                if (jobs.Count == 0)
                {
                    _notify?.Invoke("Please create an active repair job before recording a payment.", ToastLevel.Warning);
                    return;
                }

                var paidByJob = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                if (paysPage != null && paysPage.Items != null)
                {
                    foreach (PaymentDto p in paysPage.Items)
                    {
                        if (string.IsNullOrWhiteSpace(p.JobNumber)) continue;
                        if (!string.Equals(p.Status, "Completed", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(p.Status, "Partial", StringComparison.OrdinalIgnoreCase)) continue;
                        paidByJob[p.JobNumber] = (paidByJob.TryGetValue(p.JobNumber, out decimal cur) ? cur : 0m) + p.Amount;
                    }
                }

                // Filter to ONLY Repair Jobs with non-completed payment status (remaining balance > 0)
                List<RepairJobDto> unpaidJobs = jobs.Where(j =>
                {
                    decimal total = j.TotalCost > 0m ? j.TotalCost : j.EstimatedCost;
                    decimal paid = (!string.IsNullOrWhiteSpace(j.JobNumber) && paidByJob.TryGetValue(j.JobNumber, out decimal p)) ? p : 0m;
                    return total > 0m && (total - paid) > 0m;
                }).ToList();

                if (unpaidJobs.Count == 0)
                {
                    _notify?.Invoke("All active repair jobs already have completed payments.", ToastLevel.Info);
                    return;
                }

                using (var modal = new RecordPaymentModal(unpaidJobs, paidByJob, async payload =>
                {
                    await _service.CreateAsync(payload);
                }))
                {
                    if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    {
                        _notify?.Invoke("Payment recorded successfully.", ToastLevel.Success);
                        _currentPage = 1;
                        await RefreshDataAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private async void btnVoid_Click(object sender, EventArgs e) { await HandleVoidOrRefundAsync("void", "Void Payment"); }
        private async void btnRefund_Click(object sender, EventArgs e) { await HandleVoidOrRefundAsync("refund", "Refund Payment"); }

        private async Task HandleVoidOrRefundAsync(string action, string title)
        {
            if (SelectedItem == null) return;
            var fields = new List<ModalFieldSpec> { new ModalFieldSpec { Key = "Reason", Label = "Audit Reason", Required = true, IsMultiline = true } };
            using (var modal = new SimpleFormModal(title + " - " + SelectedItem.ReferenceNumber, "Confirm", fields, async v =>
            {
                await _service.PostActionAsync(SelectedItem.Id + "/" + action, new { Reason = v["Reason"] });
            }, 440, 290))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke(title + " completed and logged.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private sealed class JobChoice
        {
            public RepairJobDto Job { get; set; }
            public decimal TotalCost { get; set; }
            public decimal AlreadyPaid { get; set; }
            public decimal Remaining { get; set; }
            public override string ToString()
            {
                return string.Format("{0} - {1} (Bal: \u20B1{2:N2})", Job.JobNumber, Job.CustomerName, Remaining);
            }
        }

        private sealed class RecordPaymentModal : BaseDialog
        {
            private readonly Func<object, Task> _onSave;
            private readonly FormValidator _validator = new FormValidator();
            private readonly Dictionary<string, JobChoice> _choicesById = new Dictionary<string, JobChoice>(StringComparer.OrdinalIgnoreCase);

            private readonly SearchableDropdown _ddJob;
            private readonly Label _lblCustomerVal;
            private readonly Label _lblBranchVal;
            private readonly Label _lblTotalVal;
            private readonly Label _lblPaidVal;
            private readonly Label _lblBalanceVal;
            private readonly NumericUpDown _numAmount;
            private readonly ComboBox _cboMethod;
            private readonly TextBox _txtNotes;
            private readonly FormField _amountField;

            public RecordPaymentModal(
                List<RepairJobDto> jobs,
                Dictionary<string, decimal> paidByJob,
                Func<object, Task> onSave)
                : base(
                    "Record Payment",
                    "Record payment",
                    "Select an unpaid or partially paid repair job. Amount auto-fills with the remaining balance.",
                    600,
                    680)
            {
                _onSave = onSave;

                var root = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 1,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0),
                    Padding = new Padding(0)
                };
                root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

                int r = 0;

                // --- Section 1: Repair job ---
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(CreateSectionHeading("Repair job", topMargin: 0), 0, r++);

                var lookupItems = new List<LookupItem>();
                foreach (RepairJobDto job in jobs)
                {
                    decimal total = job.TotalCost > 0m ? job.TotalCost : job.EstimatedCost;
                    decimal paid = (!string.IsNullOrWhiteSpace(job.JobNumber) && paidByJob.TryGetValue(job.JobNumber, out decimal p)) ? p : 0m;
                    decimal rem = Math.Max(0m, total - paid);
                    var choice = new JobChoice { Job = job, TotalCost = total, AlreadyPaid = paid, Remaining = rem };
                    string key = job.Id.ToString();
                    _choicesById[key] = choice;
                    lookupItems.Add(new LookupItem { Value = key, Label = choice.ToString() });
                }

                _ddJob = new SearchableDropdown();
                _ddJob.SelectedItemChanged += (s, e) => OnJobChanged();
                var jobField = _validator.Register(
                    new FormField("Repair job (unpaid / partial only)", _ddJob, required: true, inputHeight: 42),
                    () => GetSelectedJobChoice() == null ? "Select an unpaid repair job." : null);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(jobField, 0, r++);

                // Soft blue summary card (#EFF6FF)
                var summary = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    ColumnCount = 3,
                    BackColor = Theme.DialogInfoCardBg,
                    Padding = new Padding(14, 12, 14, 12),
                    Margin = new Padding(0, 0, 0, Theme.FieldSpacing)
                };
                summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
                summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
                summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
                summary.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    var rect = new Rectangle(0, 0, summary.Width - 1, summary.Height - 1);
                    using (var path = Theme.CreateRoundedRectPath(rect, 6))
                    using (var pen = new Pen(Theme.DialogInfoCardBorder, 1f))
                        e.Graphics.DrawPath(pen, path);
                };

                _lblCustomerVal = new Label { AutoSize = true, Font = Theme.DialogLabelFont, ForeColor = Theme.DialogTextPrimary, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 8) };
                _lblBranchVal = new Label { AutoSize = true, Font = Theme.DialogHelperFont, ForeColor = Theme.DialogTextSecondary, BackColor = Color.Transparent, Margin = new Padding(0, 2, 0, 8) };
                summary.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                summary.Controls.Add(_lblCustomerVal, 0, 0);
                summary.SetColumnSpan(_lblCustomerVal, 2);
                summary.Controls.Add(_lblBranchVal, 2, 0);

                summary.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                summary.Controls.Add(new Label { Text = "Total cost", AutoSize = true, Font = Theme.DialogHelperFont, ForeColor = Theme.DialogTextSecondary, BackColor = Color.Transparent }, 0, 1);
                summary.Controls.Add(new Label { Text = "Already paid", AutoSize = true, Font = Theme.DialogHelperFont, ForeColor = Theme.DialogTextSecondary, BackColor = Color.Transparent }, 1, 1);
                summary.Controls.Add(new Label { Text = "Remaining balance", AutoSize = true, Font = Theme.DialogHelperFont, ForeColor = Theme.DialogTextSecondary, BackColor = Color.Transparent }, 2, 1);

                _lblTotalVal = new Label { AutoSize = true, Font = Theme.DialogTitleFont, ForeColor = Theme.DialogTextPrimary, BackColor = Color.Transparent };
                _lblPaidVal = new Label { AutoSize = true, Font = Theme.DialogTitleFont, ForeColor = Theme.DialogSuccess, BackColor = Color.Transparent };
                _lblBalanceVal = new Label { AutoSize = true, Font = Theme.DialogTitleFont, ForeColor = Theme.DialogError, BackColor = Color.Transparent };
                summary.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                summary.Controls.Add(_lblTotalVal, 0, 2);
                summary.Controls.Add(_lblPaidVal, 1, 2);
                summary.Controls.Add(_lblBalanceVal, 2, 2);

                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(summary, 0, r++);

                // --- Section 2: Payment details (2-column) ---
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(CreateSectionHeading("Payment details", topMargin: 4), 0, r++);

                var payGrid = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 2,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0)
                };
                payGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                payGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

                _numAmount = new NumericUpDown
                {
                    DecimalPlaces = 2,
                    Minimum = 0m,
                    Maximum = 10000000m,
                    Increment = 100m
                };
                _numAmount.ValueChanged += (s, e) => { MarkDirty(); ClearDialogError(); };
                _amountField = _validator.Register(
                    new FormField("Payment amount (\u20B1)", _numAmount, required: true, helperText: "Editable for partial payment."),
                    () =>
                    {
                        if (_numAmount.Value <= 0m) return "Amount must be greater than zero.";
                        JobChoice c = GetSelectedJobChoice();
                        if (c != null && c.Remaining > 0m && _numAmount.Value > c.Remaining)
                            return string.Format("Cannot exceed remaining balance (\u20B1{0:N2}).", c.Remaining);
                        return null;
                    });
                _amountField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

                _cboMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                _cboMethod.Items.AddRange(new object[] { "1 - Cash", "2 - Card", "3 - BankTransfer", "4 - EWallet", "5 - Check" });
                _cboMethod.SelectedIndex = 0;
                _cboMethod.SelectedIndexChanged += (s, e) => MarkDirty();
                var methodField = new FormField("Payment method", _cboMethod, required: true);
                methodField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

                payGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                payGrid.Controls.Add(_amountField, 0, 0);
                payGrid.Controls.Add(methodField, 1, 0);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(payGrid, 0, r++);

                // --- Section 3: Notes ---
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(CreateSectionHeading("Notes", topMargin: 4), 0, r++);

                _txtNotes = new TextBox { Multiline = true, AcceptsReturn = true, WordWrap = true, ScrollBars = ScrollBars.Vertical };
                _txtNotes.TextChanged += (s, e) => MarkDirty();
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(new FormField("Remarks (optional)", _txtNotes, required: false, placeholder: "Optional receipt reference or notes", inputHeight: 76), 0, r++);

                BodyPanel.Controls.Add(root);

                string initialId = lookupItems.Count > 0 ? lookupItems[0].Value : string.Empty;
                _ddJob.SetItems(lookupItems, initialId, true);
                OnJobChanged();
                ClearDirty();
            }

            private JobChoice GetSelectedJobChoice()
            {
                string key = _ddJob.SelectedValue;
                if (!string.IsNullOrWhiteSpace(key) && _choicesById.TryGetValue(key, out JobChoice choice))
                    return choice;
                return null;
            }

            private void OnJobChanged()
            {
                JobChoice choice = GetSelectedJobChoice();
                if (choice == null) return;

                _lblCustomerVal.Text = "Customer: " + (choice.Job.CustomerName ?? "-");
                _lblBranchVal.Text = "Branch: " + (choice.Job.BranchName ?? "-");
                _lblTotalVal.Text = "\u20B1" + choice.TotalCost.ToString("N2");
                _lblPaidVal.Text = "\u20B1" + choice.AlreadyPaid.ToString("N2");
                _lblBalanceVal.Text = "\u20B1" + choice.Remaining.ToString("N2");
                _lblBalanceVal.ForeColor = choice.Remaining > 0m ? Theme.DialogError : Theme.DialogSuccess;

                _numAmount.Value = Math.Min(_numAmount.Maximum, Math.Max(0m, choice.Remaining));
                _amountField.ClearError();
                ClearDialogError();
            }

            protected override async Task<bool> OnSubmitAsync()
            {
                if (!_validator.ValidateAll())
                {
                    return false;
                }

                JobChoice choice = GetSelectedJobChoice();
                int method = int.Parse(_cboMethod.SelectedItem.ToString().Split('-')[0].Trim());
                await _onSave(new
                {
                    BranchId = choice.Job.BranchId,
                    CustomerId = choice.Job.CustomerId,
                    RepairJobId = choice.Job.Id,
                    Amount = _numAmount.Value,
                    PaymentMethod = method,
                    Notes = (_txtNotes.Text ?? string.Empty).Trim()
                });
                return true;
            }
        }
    }
}
