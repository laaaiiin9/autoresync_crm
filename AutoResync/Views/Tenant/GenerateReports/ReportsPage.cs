using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Modals;
using AutoResync.Controls.Shared;
using AutoResync.DTOs.Tenant;
using AutoResync.Helpers.Dialogs;
using AutoResync.Helpers.Export;
using AutoResync.Services.Api;
using AutoResync.Services.BusinessIntelligence;
using AutoResync.Services.Session;
using AutoResync.Services.Tenant;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.Reports
{
    /// <summary>
    /// Detailed Reports module with date/day-of-week/branch filters, pagination, summary totals, CSV (Excel) and PDF export.
    /// </summary>
    public partial class ReportsPage : UserControl, IModuleView
    {
        private const int PageSize = 15;
        private readonly BiApiService _biService;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private DetailedReportResponseDto _lastReport;
        private List<DetailedReportRowDto> _filteredRows = new List<DetailedReportRowDto>();
        private bool _branchesLoaded;
        private bool _isLoading;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private ComboBox _cboPeriod;
        private ComboBox _cboDayOfWeek;
        private Label _lblPageCount;
        private Label _lblPageInfo;
        private Button _btnPrev;
        private Button _btnNext;

        public ReportsPage()
        {
            InitializeComponent();
            cboReportType.Items.Add(new LookupItem { Value = "revenue-summary", Label = "Revenue & Payment History" });
            cboReportType.Items.Add(new LookupItem { Value = "outstanding-payments", Label = "Outstanding Payments" });
            cboReportType.Items.Add(new LookupItem { Value = "repair-summary", Label = "Repair Job Summary" });
            cboReportType.Items.Add(new LookupItem { Value = "equipment-availability", Label = "Equipment Availability" });
            cboReportType.SelectedIndex = 0;

            dtStart.Value = DateTime.Today.AddMonths(-6);
            dtEnd.Value = DateTime.Today;

            cboBranch.Items.Add(new LookupItem { Value = "", Label = "All Branches" });
            cboBranch.SelectedIndex = 0;

            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode && flpToolbar != null)
            {
                ThemeManager.StyleDataGridView(dgvReport);
                dgvReport.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgvReport.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
                dgvReport.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
                dgvReport.CellFormatting += DgvReport_CellFormatting;

                var lblPeriod = new Label { Text = "Period:", AutoSize = true, Margin = new Padding(8, 8, 4, 4) };
                _cboPeriod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(96, 28), Margin = new Padding(0, 4, 6, 4) };
                _cboPeriod.Items.AddRange(new object[] { "Daily", "Weekly", "Monthly", "Yearly" });
                _cboPeriod.SelectedIndex = 2;
                _cboPeriod.SelectedIndexChanged += async (s, e) =>
                {
                    string p = _cboPeriod.SelectedItem as string;
                    dtEnd.Value = DateTime.Today;
                    if (p == "Daily") dtStart.Value = DateTime.Today;
                    else if (p == "Weekly") dtStart.Value = DateTime.Today.AddDays(-7);
                    else if (p == "Monthly") dtStart.Value = DateTime.Today.AddMonths(-1);
                    else if (p == "Yearly") dtStart.Value = DateTime.Today.AddYears(-1);
                    if (_biService != null) await RefreshDataAsync();
                };

                var lblDay = new Label { Text = "Day:", AutoSize = true, Margin = new Padding(4, 8, 4, 4) };
                _cboDayOfWeek = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(106, 28), Margin = new Padding(0, 4, 8, 4) };
                _cboDayOfWeek.Items.AddRange(new object[] { "All Days", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" });
                _cboDayOfWeek.SelectedIndex = 0;
                _cboDayOfWeek.SelectedIndexChanged += (s, e) =>
                {
                    _currentPage = 1;
                    ApplyFilterAndBindPage();
                };

                int insertIdx = flpToolbar.Controls.IndexOf(btnGenerate);
                flpToolbar.Controls.Add(lblPeriod);
                flpToolbar.Controls.Add(_cboPeriod);
                flpToolbar.Controls.Add(lblDay);
                flpToolbar.Controls.Add(_cboDayOfWeek);
                if (insertIdx >= 0)
                {
                    flpToolbar.Controls.SetChildIndex(lblPeriod, insertIdx);
                    flpToolbar.Controls.SetChildIndex(_cboPeriod, insertIdx + 1);
                    flpToolbar.Controls.SetChildIndex(lblDay, insertIdx + 2);
                    flpToolbar.Controls.SetChildIndex(_cboDayOfWeek, insertIdx + 3);
                }

                BuildPaginationBar();
            }
        }

        private void BuildPaginationBar()
        {
            var pnlPagination = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 8)
            };
            pnlPagination.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, 0, 0, pnlPagination.Width, 0);
            };

            _lblPageCount = new Label
            {
                Dock = DockStyle.Left,
                Width = 260,
                Font = Theme.CaptionFont,
                ForeColor = Theme.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Showing 0-0 of 0"
            };

            var flpPager = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            _btnPrev = new Button
            {
                Text = "Previous",
                Size = new Size(80, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Enabled = false,
                Margin = new Padding(0)
            };
            _btnPrev.FlatAppearance.BorderColor = Theme.Border;
            _btnPrev.Click += (s, e) =>
            {
                if (_currentPage > 1) { _currentPage--; ApplyFilterAndBindPage(); }
            };

            _lblPageInfo = new Label
            {
                AutoSize = true,
                Font = Theme.CaptionFont,
                ForeColor = Theme.Navy,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(12, 7, 12, 0),
                Text = "Page 1 of 1"
            };

            _btnNext = new Button
            {
                Text = "Next",
                Size = new Size(72, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Enabled = false,
                Margin = new Padding(0)
            };
            _btnNext.FlatAppearance.BorderColor = Theme.Border;
            _btnNext.Click += (s, e) =>
            {
                if (_currentPage < _totalPages) { _currentPage++; ApplyFilterAndBindPage(); }
            };

            flpPager.Controls.Add(_btnPrev);
            flpPager.Controls.Add(_lblPageInfo);
            flpPager.Controls.Add(_btnNext);

            pnlPagination.Controls.Add(flpPager);
            pnlPagination.Controls.Add(_lblPageCount);

            Controls.Add(pnlPagination);
            int summaryIdx = Controls.IndexOf(pnlSummary);
            if (summaryIdx >= 0)
            {
                Controls.SetChildIndex(pnlPagination, summaryIdx);
            }
            dgvReport.BringToFront();
        }

        public ReportsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _biService = new BiApiService(apiClient);
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            cboReportType.Items.Clear();

            // Subscription-based reporting tiers:
            // - Starter: Basic topic reports only (no Overall Branch Summary, no CSV/PDF export, single branch).
            // - Professional: Overall Branch Summary + core topic reports (no CSV/PDF export).
            // - Enterprise: Overall Branch Summary + all 4 topic reports + CSV & PDF export.
            if (UserSession.IsEnterprisePlan)
            {
                cboReportType.Items.Add(new LookupItem { Value = "overall-branch", Label = "Overall Branch Summary (All Modules)" });
                cboReportType.Items.Add(new LookupItem { Value = "revenue-summary", Label = "Revenue & Payment History" });
                cboReportType.Items.Add(new LookupItem { Value = "outstanding-payments", Label = "Outstanding Payments" });
                cboReportType.Items.Add(new LookupItem { Value = "repair-summary", Label = "Repair Job Summary" });
                cboReportType.Items.Add(new LookupItem { Value = "equipment-availability", Label = "Equipment Availability" });
                lblSubtitle.Text = "Full Enterprise Reports including Overall Branch Summary, topic breakdowns, and CSV/PDF export.";
            }
            else if (UserSession.IsProfessionalPlan)
            {
                cboReportType.Items.Add(new LookupItem { Value = "overall-branch", Label = "Overall Branch Summary (All Modules)" });
                cboReportType.Items.Add(new LookupItem { Value = "revenue-summary", Label = "Revenue & Payment History" });
                cboReportType.Items.Add(new LookupItem { Value = "repair-summary", Label = "Repair Job Summary" });
                btnExportCsv.Visible = false;
                btnExportPdf.Visible = false;
                lblSubtitle.Text = "Professional Plan Reports (Overall Branch Summary + Core Reports). Upgrade to Enterprise for full reports and CSV/PDF export.";
            }
            else
            {
                cboReportType.Items.Add(new LookupItem { Value = "revenue-summary", Label = "Revenue & Payment History (Basic)" });
                cboReportType.Items.Add(new LookupItem { Value = "repair-summary", Label = "Repair Job Summary (Basic)" });
                btnExportCsv.Visible = false;
                btnExportPdf.Visible = false;
                cboBranch.Visible = false;
                lblSubtitle.Text = "Basic Reports (" + (UserSession.PlanName ?? "Starter") + " Plan). Upgrade to Professional or Enterprise to unlock Overall Branch Reports.";
            }

            if (cboReportType.Items.Count > 0) cboReportType.SelectedIndex = 0;
        }

        public async Task RefreshDataAsync()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _biService == null || _isLoading) return;
            _isLoading = true;
            pnlError.Visible = false;
            try
            {
                if (!_branchesLoaded)
                {
                    _branchesLoaded = true;
                    try
                    {
                        foreach (LookupItem b in await _lookups.GetBranchesAsync()) cboBranch.Items.Add(b);
                    }
                    catch { }
                }

                LookupItem reportItem = cboReportType.SelectedItem as LookupItem;
                string reportType = reportItem != null ? reportItem.Value : "revenue-summary";

                int? branchId = null;
                LookupItem branchItem = cboBranch.SelectedItem as LookupItem;
                int parsedBranch;
                if (branchItem != null && int.TryParse(branchItem.Value, out parsedBranch)) branchId = parsedBranch;

                _lastReport = await _biService.GetDetailedReportAsync(reportType, dtStart.Value.Date, dtEnd.Value.Date, branchId);

                dgvReport.Columns.Clear();
                List<string> headers = _lastReport.Headers ?? new List<string>();
                string[] props = { "Col1", "Col2", "Col3", "Col4", "Col5", "NumericValue" };
                float[] weights = reportType == "overall-branch"
                    ? new float[] { 13f, 12f, 13f, 11f, 38f, 13f }
                    : new float[] { 15f, 14f, 17f, 22f, 18f, 14f };
                for (int i = 0; i < props.Length && i < headers.Count; i++)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        HeaderText = headers[i],
                        DataPropertyName = props[i],
                        FillWeight = weights[i],
                        ReadOnly = true
                    };
                    if (props[i] == "NumericValue")
                    {
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                    dgvReport.Columns.Add(col);
                }

                _currentPage = 1;
                ApplyFilterAndBindPage();
            }
            catch (Exception ex)
            {
                lblError.Text = ex.Message;
                pnlError.Visible = true;
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void ApplyFilterAndBindPage()
        {
            var source = (_lastReport != null && _lastReport.Rows != null)
                ? _lastReport.Rows
                : new List<DetailedReportRowDto>();

            string selectedDay = _cboDayOfWeek != null && _cboDayOfWeek.SelectedItem != null
                ? _cboDayOfWeek.SelectedItem.ToString()
                : "All Days";

            if (!string.Equals(selectedDay, "All Days", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse(selectedDay, true, out DayOfWeek targetDay))
            {
                _filteredRows = source.Where(r =>
                {
                    if (string.Equals(r.Col2, "Branch Overview", StringComparison.OrdinalIgnoreCase))
                        return true;
                    DateTime dt;
                    if (!string.IsNullOrWhiteSpace(r.Col4) && DateTime.TryParse(r.Col4, out dt))
                        return dt.DayOfWeek == targetDay;
                    if (!string.IsNullOrWhiteSpace(r.Col2) && DateTime.TryParse(r.Col2, out dt))
                        return dt.DayOfWeek == targetDay;
                    return false;
                }).ToList();
            }
            else
            {
                _filteredRows = source;
            }

            _totalPages = Math.Max(1, (int)Math.Ceiling(_filteredRows.Count / (double)PageSize));
            if (_currentPage < 1) _currentPage = 1;
            if (_currentPage > _totalPages) _currentPage = _totalPages;

            var pageItems = _filteredRows
                .Skip((_currentPage - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            dgvReport.SuspendLayout();
            dgvReport.DataSource = null;
            dgvReport.DataSource = pageItems;
            dgvReport.AutoResizeRows(DataGridViewAutoSizeRowsMode.AllCells);
            dgvReport.ResumeLayout();

            int start = _filteredRows.Count == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
            int end = Math.Min(_currentPage * PageSize, _filteredRows.Count);
            if (_lblPageCount != null) _lblPageCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _filteredRows.Count);
            if (_lblPageInfo != null) _lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
            if (_btnPrev != null) _btnPrev.Enabled = _currentPage > 1;
            if (_btnNext != null) _btnNext.Enabled = _currentPage < _totalPages;

            string baseSummary = _lastReport != null && !string.IsNullOrWhiteSpace(_lastReport.SummaryText)
                ? _lastReport.SummaryText
                : string.Empty;
            lblSummary.Text = !string.Equals(selectedDay, "All Days", StringComparison.OrdinalIgnoreCase)
                ? string.Format("{0}  |  Filtered to {1}s ({2} matching row(s))", baseSummary, selectedDay, _filteredRows.Count)
                : baseSummary;
        }

        private void DgvReport_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
            if (dgvReport.Columns[e.ColumnIndex].DataPropertyName == "NumericValue" && e.Value is decimal dec)
            {
                LookupItem reportItem = cboReportType.SelectedItem as LookupItem;
                string reportType = reportItem != null ? reportItem.Value : string.Empty;
                if (reportType == "equipment-availability")
                {
                    e.Value = dec.ToString("N0");
                }
                else
                {
                    e.Value = dec == 0m ? "-" : ("\u20B1" + dec.ToString("N2"));
                }
                e.FormattingApplied = true;
            }
        }

        private async void BtnGenerate_Click(object sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            if (_lastReport == null || _filteredRows == null || _filteredRows.Count == 0)
            {
                _notify?.Invoke("No report rows to export.", ToastLevel.Warning);
                return;
            }

            using (var dialog = new SaveFileDialog
            {
                Filter = "CSV (Excel) (*.csv)|*.csv",
                FileName = string.Format("AutoResync_{0}_{1:yyyyMMdd}.csv", _lastReport.ReportTitle.Replace(" ", "_"), DateTime.Now)
            })
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                var sb = new StringBuilder();
                sb.AppendLine(string.Join(",", _lastReport.Headers));
                foreach (DetailedReportRowDto r in _filteredRows)
                {
                    sb.AppendLine(string.Format("\"{0}\",\"{1}\",\"{2}\",\"{3}\",\"{4}\",{5:0.00}",
                        r.Col1, r.Col2, r.Col3, r.Col4, r.Col5, r.NumericValue));
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                _notify?.Invoke("Report exported to CSV successfully.", ToastLevel.Success);
            }
        }

        private void BtnExportPdf_Click(object sender, EventArgs e)
        {
            if (_lastReport == null || _filteredRows == null || _filteredRows.Count == 0)
            {
                _notify?.Invoke("No report rows to export.", ToastLevel.Warning);
                return;
            }

            using (var dialog = new SaveFileDialog
            {
                Filter = "PDF Document (*.pdf)|*.pdf",
                FileName = string.Format("AutoResync_{0}_{1:yyyyMMdd}.pdf", _lastReport.ReportTitle.Replace(" ", "_"), DateTime.Now)
            })
            {
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                var rows = new List<List<string>>();
                foreach (DetailedReportRowDto r in _filteredRows)
                {
                    rows.Add(new List<string>
                    {
                        r.Col1 ?? string.Empty,
                        r.Col2 ?? string.Empty,
                        r.Col3 ?? string.Empty,
                        r.Col4 ?? string.Empty,
                        r.Col5 ?? string.Empty,
                        r.NumericValue.ToString("N2")
                    });
                }

                string subtitle = string.Format("Date Range: {0:MMMM dd, yyyy} to {1:MMMM dd, yyyy}", dtStart.Value.Date, dtEnd.Value.Date);
                SimplePdfExporter.ExportReport(
                    dialog.FileName,
                    _lastReport.ReportTitle,
                    subtitle,
                    _lastReport.SummaryText,
                    _lastReport.Headers,
                    rows);

                _notify?.Invoke("Report exported to PDF successfully.", ToastLevel.Success);
            }
        }
    }
}
