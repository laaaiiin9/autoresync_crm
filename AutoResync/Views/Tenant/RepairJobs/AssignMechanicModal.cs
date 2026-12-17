using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Tenant;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Views.Tenant.RepairJobs
{
    /// <summary>
    /// Visual mechanic assignment modal displaying each mechanic's active workload,
    /// completed jobs, completion rate, customer rating, performance tier, and availability.
    /// </summary>
    public partial class AssignMechanicModal : BaseForm
    {
        private readonly List<MechanicWorkloadDetailDto> _mechanics;
        private readonly Func<int, string, Task> _onAssign;

        public AssignMechanicModal()
        {
            InitializeComponent();
            _mechanics = new List<MechanicWorkloadDetailDto>();
            ConfigureGrid();
            ThemeManager.ApplyTheme(this);
            ThemeManager.StyleDataGridView(dgvMechanics);
        }

        public AssignMechanicModal(
            string jobNumber,
            List<MechanicWorkloadDetailDto> mechanics,
            Func<int, string, Task> onAssign) : this()
        {
            _mechanics = mechanics ?? new List<MechanicWorkloadDetailDto>();
            _onAssign = onAssign;
            Text = "Assign Mechanic - " + jobNumber;
            lblTitle.Text = "Assign Mechanic - " + jobNumber;
            dgvMechanics.DataSource = _mechanics;
        }

        private void ConfigureGrid()
        {
            dgvMechanics.Columns.Clear();
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mechanic", DataPropertyName = "FullName", FillWeight = 135 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Branch", DataPropertyName = "BranchName", FillWeight = 105 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Active", DataPropertyName = "ActiveAssignedJobs", FillWeight = 55 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Completed", DataPropertyName = "CompletedJobs", FillWeight = 70 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rate", DataPropertyName = "CompletionRateDisplay", FillWeight = 60 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rating", DataPropertyName = "RatingDisplay", FillWeight = 72 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Performance", DataPropertyName = "PerformanceIndicator", FillWeight = 145 });
            dgvMechanics.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Availability", DataPropertyName = "Availability", FillWeight = 80 });
            dgvMechanics.CellFormatting += DgvMechanics_CellFormatting;
        }

        private void DgvMechanics_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value == null) return;
            string col = dgvMechanics.Columns[e.ColumnIndex].HeaderText;
            string text = e.Value.ToString();

            if (col == "Performance")
            {
                if (text.StartsWith("Top Performer")) { e.CellStyle.ForeColor = AppTheme.Success; e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold); }
                else if (text.StartsWith("Good")) { e.CellStyle.ForeColor = AppTheme.Primary; e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold); }
                else if (text.StartsWith("Needs Attention")) { e.CellStyle.ForeColor = AppTheme.Danger; e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold); }
            }
            else if (col == "Availability")
            {
                if (text == "Available") { e.CellStyle.ForeColor = AppTheme.Success; e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold); }
                else if (text == "Busy") { e.CellStyle.ForeColor = AppTheme.Danger; e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold); }
            }
        }

        private async void BtnAssign_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode) return;
            pnlError.Visible = false;

            if (dgvMechanics.SelectedRows.Count == 0)
            {
                ShowError("Please select a mechanic from the table.");
                return;
            }

            int idx = dgvMechanics.SelectedRows[0].Index;
            if (idx < 0 || idx >= _mechanics.Count) return;

            btnAssign.Enabled = false;
            try
            {
                MechanicWorkloadDetailDto selected = _mechanics[idx];
                if (_onAssign != null)
                    await _onAssign(selected.EmployeeId, string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim());
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                ShowError(UserMessageService.FormatUserMessage(ex));
            }
            finally
            {
                btnAssign.Enabled = true;
            }
        }

        private void ShowError(string message)
        {
            lblError.Text = message ?? string.Empty;
            pnlError.Visible = !string.IsNullOrWhiteSpace(message);
        }
    }
}
