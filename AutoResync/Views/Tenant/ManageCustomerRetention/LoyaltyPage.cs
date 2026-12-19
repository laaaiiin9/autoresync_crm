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

namespace AutoResync.Views.Tenant.Loyalty
{
    public partial class LoyaltyPage : UserControl, IModuleView
    {
        private const int PageSize = 10;
        private readonly ApiClient _apiClient;
        private readonly TenantCrudApiService<LoyaltyProgramDto> _service;
        private readonly Action<string, ToastLevel> _notify;
        private readonly Func<Task<RetentionBiSnapshotDto>> _getBiSnapshot;
        private readonly Func<string, Task> _openBiChart;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private bool _isLoading;

        private static bool IsCallerOwner
        {
            get { return UserSession.Roles != null && UserSession.Roles.Any(r => string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase)); }
        }

        public LoyaltyPage()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0) cboRecordScope.SelectedIndex = 0;
        }

        public LoyaltyPage(
            ApiClient apiClient,
            Action<string, ToastLevel> notify,
            Func<Task<RetentionBiSnapshotDto>> getBiSnapshot = null,
            Func<string, Task> openBiChart = null) : this()
        {
            _apiClient = apiClient;
            _service = new TenantCrudApiService<LoyaltyProgramDto>(apiClient, "api/loyalty/programs");
            _notify = notify;
            _getBiSnapshot = getBiSnapshot;
            _openBiChart = openBiChart;
            if (!IsCallerOwner)
            {
                btnAdd.Text = "+ Propose Loyalty Program";
                btnAdd.Width = 196;
            }
            UpdateActionButtons();
        }

        private LoyaltyProgramDto SelectedItem
        {
            get { return dgvPrograms.SelectedRows.Count > 0 ? dgvPrograms.SelectedRows[0].DataBoundItem as LoyaltyProgramDto : null; }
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
                string search = (txtSearch.Text ?? string.Empty).Trim();
                PagedResultDto<LoyaltyProgramDto> page = await _service.GetPagedAsync(_currentPage, PageSize, search, IncludeArchived);
                List<LoyaltyProgramDto> fetched = page != null && page.Items != null ? page.Items : new List<LoyaltyProgramDto>();
                List<LoyaltyProgramDto> items = ShowArchivedOnly ? fetched.FindAll(x => x.IsDeleted) : fetched;
                int totalCount = ShowArchivedOnly ? items.Count : (page != null ? page.TotalCount : 0);
                _totalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

                dgvPrograms.DataSource = null;
                dgvPrograms.DataSource = items;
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
            LoyaltyProgramDto item = SelectedItem;
            bool hasRow = item != null;
            bool archived = hasRow && item.IsDeleted;
            btnEdit.Enabled = hasRow && !archived;
            btnDeactivate.Enabled = hasRow && !archived;
            btnRestore.Enabled = hasRow && archived;

            bool isPending = hasRow && !archived && string.Equals(item.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase);
            btnReview.Visible = IsCallerOwner && isPending;
            btnReview.Enabled = IsCallerOwner && isPending;
        }

        private async void btnSearch_Click(object sender, EventArgs e) { _currentPage = 1; await RefreshDataAsync(); }
        private async void txtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _currentPage = 1; await RefreshDataAsync(); } }
        private async void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e) { if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _service == null) return; _currentPage = 1; await RefreshDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await RefreshDataAsync(); }
        private async void btnPrev_Click(object sender, EventArgs e) { if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); } }
        private async void btnNext_Click(object sender, EventArgs e) { if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); } }
        private void dgvPrograms_SelectionChanged(object sender, EventArgs e) { UpdateActionButtons(); }

        private void dgvPrograms_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt) { e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy"); e.FormattingApplied = true; }
            if (e.RowIndex < 0 || e.RowIndex >= dgvPrograms.Rows.Count) return;
            var item = dgvPrograms.Rows[e.RowIndex].DataBoundItem as LoyaltyProgramDto;
            if (item != null && item.IsDeleted)
            {
                e.CellStyle.ForeColor = AppTheme.SecondaryText;
                e.CellStyle.BackColor = Color.FromArgb(248, 249, 250);
            }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            string title = IsCallerOwner ? "Create Loyalty Program" : "Propose Loyalty Program";
            string saveBtn = IsCallerOwner ? "Create" : "Submit proposal";
            string infoBanner = IsCallerOwner
                ? "This program will be approved automatically."
                : "This proposal will be sent to the Owner for approval.";

            using (var modal = new LoyaltyProgramModal(title, saveBtn, infoBanner, null, async payload => { await _service.CreateAsync(payload); }))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Loyalty program saved successfully.", ToastLevel.Success);
                    _currentPage = 1;
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            LoyaltyProgramDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var modal = new LoyaltyProgramModal("Edit Loyalty Program", "Save changes", null, item, async payload => { await _service.UpdateAsync(item.Id, payload); }))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Loyalty program updated successfully.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnReview_Click(object sender, EventArgs e)
        {
            if (!IsCallerOwner || SelectedItem == null) return;
            if (!string.Equals(SelectedItem.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)) return;

            RetentionBiSnapshotDto snap = _getBiSnapshot != null ? await _getBiSnapshot() : null;
            string detailsSummary = string.Format(
                "Program: {0}\r\nRate: {1} pts/\u20B1  |  Value: \u20B1{2:0.00}/pt  |  Min Redeem: {3} pts\r\nValidity: {4:MMMM dd, yyyy} to {5}",
                SelectedItem.Name, SelectedItem.PointsPerCurrencyUnit, SelectedItem.CurrencyValuePerPoint,
                SelectedItem.MinimumRedeemablePoints, SelectedItem.ValidFrom, SelectedItem.ValidUntilDisplay);

            using (var modal = new OwnerProposalReviewModal(
                "Review Loyalty Program Proposal", detailsSummary, SelectedItem.ProposedByName, SelectedItem.BiBasis,
                SelectedItem.BiFinding, SelectedItem.ExpectedOutcome, snap, _openBiChart,
                async (approve, remarks) =>
                {
                    await _apiClient.PostJsonAsync<object, LoyaltyProgramDto>(
                        "api/loyalty/programs/" + SelectedItem.Id + "/review",
                        new { Approve = approve, Remarks = remarks });
                }))
            {
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _notify?.Invoke("Loyalty program proposal reviewed.", ToastLevel.Success);
                    await RefreshDataAsync();
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            LoyaltyProgramDto item = SelectedItem;
            if (item == null || item.IsDeleted) return;
            using (var confirm = new SoftDeleteConfirmDialog("Loyalty Program", item.Name, "Customer loyalty balances and transaction history will be preserved."))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _service.SoftDeleteAsync(item.Id); _notify?.Invoke("Loyalty program archived successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            LoyaltyProgramDto item = SelectedItem;
            if (item == null || !item.IsDeleted) return;
            try { await _service.RestoreAsync(item.Id); _notify?.Invoke("Loyalty program restored successfully.", ToastLevel.Success); await RefreshDataAsync(); }
            catch (Exception ex) { _notify?.Invoke(ex.Message, ToastLevel.Error); }
        }
    }

    internal sealed class LoyaltyProgramModal : BaseDialog
    {
        private readonly Func<object, Task> _onSave;
        private readonly FormValidator _validator = new FormValidator();

        private readonly TextBox _txtName;
        private readonly NumericUpDown _numPtsPerUnit;
        private readonly NumericUpDown _numValPerPt;
        private readonly NumericUpDown _numMinRedeem;
        private readonly Label _lblRulePreview;
        private readonly DateTimePicker _dtValidFrom;
        private readonly DateTimePicker _dtValidUntil;
        private readonly CheckBox _chkNoExpiry;
        private readonly ComboBox _cboBiBasis;
        private readonly TextBox _txtReason;

        public LoyaltyProgramModal(
            string title,
            string saveText,
            string infoBannerText,
            LoyaltyProgramDto existing,
            Func<object, Task> onSave)
            : base(title, saveText, infoBannerText, 600, 740)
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

            // --- Section 1: Program ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Program", topMargin: 0), 0, r++);

            _txtName = new TextBox { Text = existing != null ? (existing.Name ?? string.Empty) : string.Empty };
            _txtName.TextChanged += (s, e) => MarkDirty();
            var nameField = _validator.Register(
                new FormField("Program name", _txtName, required: true, placeholder: "e.g. Repair Rewards"),
                () => string.IsNullOrWhiteSpace((_txtName.Text ?? string.Empty).Trim()) ? "Enter a program name." : null);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(nameField, 0, r++);

            // --- Section 2: Points rules (2-column grid + live rule preview) ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Points rules", topMargin: 4), 0, r++);

            var pointsGrid = CreateTwoColumnGrid();

            _numPtsPerUnit = new NumericUpDown
            {
                DecimalPlaces = 2,
                Minimum = 0.01m,
                Maximum = 1000m,
                Increment = 0.01m,
                Value = existing != null && existing.PointsPerCurrencyUnit >= 0.01m ? existing.PointsPerCurrencyUnit : 0.01m
            };
            _numPtsPerUnit.ValueChanged += (s, e) => { MarkDirty(); UpdateRulePreview(); };
            var ptsField = _validator.Register(
                new FormField("Points per currency unit", _numPtsPerUnit, required: true),
                () => _numPtsPerUnit.Value <= 0m ? "Must be greater than zero." : null);
            ptsField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            _numValPerPt = new NumericUpDown
            {
                DecimalPlaces = 2,
                Minimum = 0.01m,
                Maximum = 100000m,
                Increment = 0.50m,
                Value = existing != null && existing.CurrencyValuePerPoint >= 0.01m ? existing.CurrencyValuePerPoint : 1.00m
            };
            _numValPerPt.ValueChanged += (s, e) => { MarkDirty(); UpdateRulePreview(); };
            var valField = _validator.Register(
                new FormField("Value per point (\u20B1)", _numValPerPt, required: true),
                () => _numValPerPt.Value <= 0m ? "Must be greater than zero." : null);
            valField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

            _numMinRedeem = new NumericUpDown
            {
                DecimalPlaces = 0,
                Minimum = 1,
                Maximum = 1000000,
                Increment = 10,
                Value = existing != null && existing.MinimumRedeemablePoints >= 1 ? existing.MinimumRedeemablePoints : 100
            };
            _numMinRedeem.ValueChanged += (s, e) => MarkDirty();
            var minField = _validator.Register(
                new FormField("Minimum redeemable points", _numMinRedeem, required: true),
                () => _numMinRedeem.Value < 1 ? "Must be at least 1 point." : null);
            minField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            // Live calculation preview card (#EFF6FF soft blue box)
            var previewContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 22, 0, Theme.FieldSpacing),
                Height = 52,
                BackColor = Theme.DialogInfoCardBg,
                Padding = new Padding(12, 8, 12, 8)
            };
            previewContainer.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, previewContainer.Width - 1, previewContainer.Height - 1);
                using (var path = Theme.CreateRoundedRectPath(rect, 6))
                {
                    using (var fill = new SolidBrush(Theme.DialogInfoCardBg))
                        e.Graphics.FillPath(fill, path);
                    using (var pen = new Pen(Theme.DialogInfoCardBorder, 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };
            _lblRulePreview = new Label
            {
                Dock = DockStyle.Fill,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            previewContainer.Controls.Add(_lblRulePreview);

            pointsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pointsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pointsGrid.Controls.Add(ptsField, 0, 0);
            pointsGrid.Controls.Add(valField, 1, 0);
            pointsGrid.Controls.Add(minField, 0, 1);
            pointsGrid.Controls.Add(previewContainer, 1, 1);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(pointsGrid, 0, r++);

            // --- Section 3: Validity (2-column dates + "No expiry" checkbox) ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Validity", topMargin: 4), 0, r++);

            var validityGrid = CreateTwoColumnGrid();

            _dtValidFrom = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM dd, yyyy",
                Value = existing != null && existing.ValidFrom > DateTime.MinValue ? existing.ValidFrom : DateTime.Today
            };
            _dtValidFrom.ValueChanged += (s, e) => MarkDirty();
            var fromField = new FormField("Valid from", _dtValidFrom, required: true);
            fromField.Margin = new Padding(0, 0, 8, Theme.FieldSpacing);

            _dtValidUntil = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM dd, yyyy",
                Value = (existing != null && existing.ValidUntil.HasValue) ? existing.ValidUntil.Value : DateTime.Today.AddMonths(6)
            };
            _dtValidUntil.ValueChanged += (s, e) => MarkDirty();

            _chkNoExpiry = new CheckBox
            {
                Text = "No expiry",
                AccessibleName = "No expiry",
                AutoSize = true,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                Checked = existing != null && !existing.ValidUntil.HasValue
            };
            _dtValidUntil.Enabled = !_chkNoExpiry.Checked;

            var untilField = _validator.Register(
                new FormField("Valid until", _dtValidUntil, required: false, extraBelowInput: _chkNoExpiry),
                () => (!_chkNoExpiry.Checked && _dtValidUntil.Value.Date < _dtValidFrom.Value.Date)
                    ? "Valid until cannot be earlier than Valid from."
                    : null);
            untilField.Margin = new Padding(8, 0, 0, Theme.FieldSpacing);

            _chkNoExpiry.CheckedChanged += (s, e) =>
            {
                MarkDirty();
                _dtValidUntil.Enabled = !_chkNoExpiry.Checked;
                if (_chkNoExpiry.Checked) untilField.ClearError();
            };

            validityGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            validityGrid.Controls.Add(fromField, 0, 0);
            validityGrid.Controls.Add(untilField, 1, 0);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(validityGrid, 0, r++);

            // --- Section 4: Approval details ---
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(CreateSectionHeading("Approval details", topMargin: 4), 0, r++);

            _cboBiBasis = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboBiBasis.Items.AddRange(new object[]
            {
                "Customer Retention Rate",
                "Sales Performance (Revenue Trend)",
                "Branch Performance",
                "Customer Feedback & Complaints",
                "Repair Volume & Workload"
            });
            if (existing != null && !string.IsNullOrWhiteSpace(existing.BiBasis) && _cboBiBasis.Items.Contains(existing.BiBasis))
                _cboBiBasis.SelectedItem = existing.BiBasis;
            else
                _cboBiBasis.SelectedIndex = 0;
            _cboBiBasis.SelectedIndexChanged += (s, e) => MarkDirty();

            var biField = new FormField("BI basis (KPI / graph source)", _cboBiBasis, required: true);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(biField, 0, r++);

            _txtReason = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                Text = existing != null ? (existing.BiFinding ?? string.Empty) : string.Empty
            };
            _txtReason.TextChanged += (s, e) => MarkDirty();
            var reasonField = _validator.Register(
                new FormField("Reason", _txtReason, required: true, placeholder: "Why is this program being created?", inputHeight: 84),
                () => string.IsNullOrWhiteSpace((_txtReason.Text ?? string.Empty).Trim())
                    ? "Enter a reason for creating this program."
                    : null);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(reasonField, 0, r++);

            BodyPanel.Controls.Add(root);

            UpdateRulePreview();
            ClearDirty();
            Shown += (s, e) => _txtName.Focus();
        }

        private static TableLayoutPanel CreateTwoColumnGrid()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            return grid;
        }

        private void UpdateRulePreview()
        {
            decimal pts = _numPtsPerUnit.Value;
            decimal val = _numValPerPt.Value;
            decimal spendForOnePoint = pts > 0m ? Math.Round(1m / pts, 2) : 0m;
            string spendDisplay = spendForOnePoint == Math.Truncate(spendForOnePoint)
                ? spendForOnePoint.ToString("N0")
                : spendForOnePoint.ToString("N2");
            _lblRulePreview.Text = string.Format("Spend \u20B1{0} = 1 point\r\n1 point = \u20B1{1:N2}", spendDisplay, val);
        }

        protected override async Task<bool> OnSubmitAsync()
        {
            if (!_validator.ValidateAll())
            {
                return false;
            }

            await _onSave(new
            {
                Name = _txtName.Text.Trim(),
                Description = (string)null,
                PointsPerCurrencyUnit = _numPtsPerUnit.Value,
                CurrencyValuePerPoint = _numValPerPt.Value,
                MinimumRedeemablePoints = (int)_numMinRedeem.Value,
                ValidFrom = _dtValidFrom.Value.Date.ToString("yyyy-MM-dd"),
                ValidUntil = _chkNoExpiry.Checked ? null : _dtValidUntil.Value.Date.ToString("yyyy-MM-dd"),
                BiBasis = _cboBiBasis.SelectedItem != null ? _cboBiBasis.SelectedItem.ToString() : "Customer Retention Rate",
                BiFinding = _txtReason.Text.Trim(),
                ExpectedOutcome = (string)null,
                IsActive = true
            });
            return true;
        }
    }
}
