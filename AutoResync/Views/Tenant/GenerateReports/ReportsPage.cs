using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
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

namespace AutoResync.Views.Tenant.Reports
{
    /// <summary>
    /// Detailed Reports module with date/branch filters, summary totals, CSV (Excel) and PDF export.
    /// </summary>
    public partial class ReportsPage : UserControl, IModuleView
    {
        private readonly BiApiService _biService;
        private readonly TenantLookupService _lookups;
        private readonly Action<string, ToastLevel> _notify;
        private DetailedReportResponseDto _lastReport;
        private bool _branchesLoaded;
        private bool _isLoading;
        private ComboBox _cboPeriod;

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
                var lblPeriod = new Label { Text = "Period:", AutoSize = true, Margin = new Padding(8, 8, 4, 4) };
                _cboPeriod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Size = new System.Drawing.Size(112, 28), Margin = new Padding(0, 4, 8, 4) };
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

                int insertIdx = flpToolbar.Controls.IndexOf(btnGenerate);
                flpToolbar.Controls.Add(lblPeriod);
                flpToolbar.Controls.Add(_cboPeriod);
                if (insertIdx >= 0)
                {
                    flpToolbar.Controls.SetChildIndex(lblPeriod, insertIdx);
                    flpToolbar.Controls.SetChildIndex(_cboPeriod, insertIdx + 1);
                }
            }
        }

        public ReportsPage(ApiClient apiClient, Action<string, ToastLevel> notify) : this()
        {
            _biService = new BiApiService(apiClient);
            _lookups = new TenantLookupService(apiClient);
            _notify = notify;

            // Starter & Professional: Basic Reports only (2 core reports, no CSV/PDF export).
            // Enterprise: Full Reports (all 4 reports + CSV & PDF export).
            if (!UserSession.IsEnterprisePlan)
            {
                cboReportType.Items.Clear();
                cboReportType.Items.Add(new LookupItem { Value = "revenue-summary", Label = "Revenue & Payment History (Basic)" });
                cboReportType.Items.Add(new LookupItem { Value = "repair-summary", Label = "Repair Job Summary (Basic)" });
                cboReportType.SelectedIndex = 0;

                btnExportCsv.Visible = false;
                btnExportPdf.Visible = false;
                lblSubtitle.Text = "Basic Reports (" + (UserSession.PlanName ?? "Starter") + " Plan). Upgrade to Enterprise for full reports and CSV/PDF export.";
            }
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
                for (int i = 0; i < props.Length && i < headers.Count; i++)
                {
                    dgvReport.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        HeaderText = headers[i],
                        DataPropertyName = props[i]
                    });
                }

                dgvReport.DataSource = null;
                dgvReport.DataSource = _lastReport.Rows ?? new List<DetailedReportRowDto>();
                lblSummary.Text = _lastReport.SummaryText ?? string.Empty;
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

        private async void BtnGenerate_Click(object sender, EventArgs e)
        {
            await RefreshDataAsync();
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            if (_lastReport == null || _lastReport.Rows == null || _lastReport.Rows.Count == 0)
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
                foreach (DetailedReportRowDto r in _lastReport.Rows)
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
            if (_lastReport == null || _lastReport.Rows == null || _lastReport.Rows.Count == 0)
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
                foreach (DetailedReportRowDto r in _lastReport.Rows)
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
