namespace AutoResync.Views.Tenant.Dashboard
{
    partial class TenantDashboardPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Panel pnlError;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.FlowLayoutPanel flpFilters;
        private System.Windows.Forms.Label lblFrom;
        private System.Windows.Forms.DateTimePicker dtStart;
        private System.Windows.Forms.Label lblTo;
        private System.Windows.Forms.DateTimePicker dtEnd;
        private System.Windows.Forms.Label lblBranch;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Label lblPeriod;
        private System.Windows.Forms.ComboBox cboPeriod;
        private System.Windows.Forms.Button btnApply;
        private System.Windows.Forms.Button btnClear;
        private System.Windows.Forms.Panel pnlScrollHost;
        private System.Windows.Forms.FlowLayoutPanel flpKpis;
        private System.Windows.Forms.FlowLayoutPanel flpCharts;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.pnlError = new System.Windows.Forms.Panel();
            this.lblError = new System.Windows.Forms.Label();
            this.flpFilters = new System.Windows.Forms.FlowLayoutPanel();
            this.lblFrom = new System.Windows.Forms.Label();
            this.dtStart = new System.Windows.Forms.DateTimePicker();
            this.lblTo = new System.Windows.Forms.Label();
            this.dtEnd = new System.Windows.Forms.DateTimePicker();
            this.lblBranch = new System.Windows.Forms.Label();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.lblPeriod = new System.Windows.Forms.Label();
            this.cboPeriod = new System.Windows.Forms.ComboBox();
            this.btnApply = new System.Windows.Forms.Button();
            this.btnClear = new System.Windows.Forms.Button();
            this.pnlScrollHost = new System.Windows.Forms.Panel();
            this.flpCharts = new System.Windows.Forms.FlowLayoutPanel();
            this.flpKpis = new System.Windows.Forms.FlowLayoutPanel();
            this.pnlHeader.SuspendLayout();
            this.pnlError.SuspendLayout();
            this.flpFilters.SuspendLayout();
            this.pnlScrollHost.SuspendLayout();
            this.SuspendLayout();

            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(952, 64);
            this.pnlHeader.TabIndex = 0;

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(124, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Dashboard";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(344, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Role-scoped KPIs and Business Intelligence analytics.";

            this.pnlError.BackColor = System.Drawing.Color.FromArgb(254, 242, 242);
            this.pnlError.Controls.Add(this.lblError);
            this.pnlError.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlError.Location = new System.Drawing.Point(24, 74);
            this.pnlError.Name = "pnlError";
            this.pnlError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.pnlError.Size = new System.Drawing.Size(952, 34);
            this.pnlError.TabIndex = 1;
            this.pnlError.Visible = false;

            this.lblError.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.lblError.Location = new System.Drawing.Point(12, 8);
            this.lblError.Name = "lblError";
            this.lblError.Size = new System.Drawing.Size(928, 18);
            this.lblError.TabIndex = 0;

            this.flpFilters.AutoSize = true;
            this.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpFilters.BackColor = System.Drawing.Color.White;
            this.flpFilters.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.flpFilters.Controls.Add(this.lblFrom);
            this.flpFilters.Controls.Add(this.dtStart);
            this.flpFilters.Controls.Add(this.lblTo);
            this.flpFilters.Controls.Add(this.dtEnd);
            this.flpFilters.Controls.Add(this.lblBranch);
            this.flpFilters.Controls.Add(this.cboBranch);
            this.flpFilters.Controls.Add(this.lblPeriod);
            this.flpFilters.Controls.Add(this.cboPeriod);
            this.flpFilters.Controls.Add(this.btnApply);
            this.flpFilters.Controls.Add(this.btnClear);
            this.flpFilters.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpFilters.Location = new System.Drawing.Point(24, 116);
            this.flpFilters.MinimumSize = new System.Drawing.Size(0, 60);
            this.flpFilters.Name = "flpFilters";
            this.flpFilters.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.flpFilters.Size = new System.Drawing.Size(952, 60);
            this.flpFilters.TabIndex = 2;

            this.lblFrom.AutoSize = true;
            this.lblFrom.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.lblFrom.Location = new System.Drawing.Point(16, 20);
            this.lblFrom.Margin = new System.Windows.Forms.Padding(0, 8, 6, 6);
            this.lblFrom.Name = "lblFrom";
            this.lblFrom.Size = new System.Drawing.Size(40, 17);
            this.lblFrom.TabIndex = 0;
            this.lblFrom.Text = "From:";

            this.dtStart.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtStart.Location = new System.Drawing.Point(62, 16);
            this.dtStart.Margin = new System.Windows.Forms.Padding(0, 4, 16, 4);
            this.dtStart.Name = "dtStart";
            this.dtStart.Size = new System.Drawing.Size(124, 28);
            this.dtStart.TabIndex = 1;

            this.lblTo.AutoSize = true;
            this.lblTo.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.lblTo.Location = new System.Drawing.Point(202, 20);
            this.lblTo.Margin = new System.Windows.Forms.Padding(0, 8, 6, 6);
            this.lblTo.Name = "lblTo";
            this.lblTo.Size = new System.Drawing.Size(24, 17);
            this.lblTo.TabIndex = 2;
            this.lblTo.Text = "To:";

            this.dtEnd.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtEnd.Location = new System.Drawing.Point(232, 16);
            this.dtEnd.Margin = new System.Windows.Forms.Padding(0, 4, 16, 4);
            this.dtEnd.Name = "dtEnd";
            this.dtEnd.Size = new System.Drawing.Size(124, 28);
            this.dtEnd.TabIndex = 3;

            this.lblBranch.AutoSize = true;
            this.lblBranch.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.lblBranch.Location = new System.Drawing.Point(372, 20);
            this.lblBranch.Margin = new System.Windows.Forms.Padding(0, 8, 6, 6);
            this.lblBranch.Name = "lblBranch";
            this.lblBranch.Size = new System.Drawing.Size(50, 17);
            this.lblBranch.TabIndex = 4;
            this.lblBranch.Text = "Branch:";

            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.Location = new System.Drawing.Point(428, 16);
            this.cboBranch.Margin = new System.Windows.Forms.Padding(0, 4, 16, 4);
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.Size = new System.Drawing.Size(215, 28);
            this.cboBranch.TabIndex = 5;

            this.lblPeriod.AutoSize = true;
            this.lblPeriod.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.lblPeriod.Location = new System.Drawing.Point(659, 20);
            this.lblPeriod.Margin = new System.Windows.Forms.Padding(0, 8, 6, 6);
            this.lblPeriod.Name = "lblPeriod";
            this.lblPeriod.Size = new System.Drawing.Size(48, 17);
            this.lblPeriod.TabIndex = 6;
            this.lblPeriod.Text = "Period:";

            this.cboPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPeriod.Items.AddRange(new object[] { "Daily", "Weekly", "Monthly", "Yearly" });
            this.cboPeriod.Location = new System.Drawing.Point(713, 16);
            this.cboPeriod.Margin = new System.Windows.Forms.Padding(0, 4, 18, 4);
            this.cboPeriod.Name = "cboPeriod";
            this.cboPeriod.Size = new System.Drawing.Size(116, 28);
            this.cboPeriod.TabIndex = 7;

            this.btnApply.BackColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnApply.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnApply.FlatAppearance.BorderSize = 0;
            this.btnApply.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnApply.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
            this.btnApply.ForeColor = System.Drawing.Color.White;
            this.btnApply.Location = new System.Drawing.Point(847, 14);
            this.btnApply.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.btnApply.Name = "btnApply";
            this.btnApply.Size = new System.Drawing.Size(118, 32);
            this.btnApply.TabIndex = 8;
            this.btnApply.Text = "Apply Filters";
            this.btnApply.UseVisualStyleBackColor = false;
            this.btnApply.Click += new System.EventHandler(this.BtnApply_Click);

            this.btnClear.BackColor = System.Drawing.Color.White;
            this.btnClear.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnClear.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnClear.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClear.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.btnClear.Location = new System.Drawing.Point(973, 14);
            this.btnClear.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(76, 32);
            this.btnClear.TabIndex = 9;
            this.btnClear.Text = "Clear";
            this.btnClear.UseVisualStyleBackColor = false;
            this.btnClear.Click += new System.EventHandler(this.BtnClear_Click);

            this.pnlScrollHost.AutoScroll = true;
            this.pnlScrollHost.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlScrollHost.Controls.Add(this.flpCharts);
            this.pnlScrollHost.Controls.Add(this.flpKpis);
            this.pnlScrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlScrollHost.Location = new System.Drawing.Point(24, 176);
            this.pnlScrollHost.Name = "pnlScrollHost";
            this.pnlScrollHost.Padding = new System.Windows.Forms.Padding(0, 14, 0, 14);
            this.pnlScrollHost.Size = new System.Drawing.Size(952, 480);
            this.pnlScrollHost.TabIndex = 3;

            this.flpKpis.AutoSize = true;
            this.flpKpis.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpKpis.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpKpis.Location = new System.Drawing.Point(0, 12);
            this.flpKpis.MinimumSize = new System.Drawing.Size(0, 120);
            this.flpKpis.Name = "flpKpis";
            this.flpKpis.Size = new System.Drawing.Size(952, 120);
            this.flpKpis.TabIndex = 0;

            this.flpCharts.AutoSize = true;
            this.flpCharts.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpCharts.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpCharts.Location = new System.Drawing.Point(0, 132);
            this.flpCharts.MinimumSize = new System.Drawing.Size(0, 260);
            this.flpCharts.Name = "flpCharts";
            this.flpCharts.Padding = new System.Windows.Forms.Padding(0, 8, 0, 16);
            this.flpCharts.Size = new System.Drawing.Size(952, 260);
            this.flpCharts.TabIndex = 1;

            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.pnlScrollHost);
            this.Controls.Add(this.flpFilters);
            this.Controls.Add(this.pnlError);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "TenantDashboardPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlError.ResumeLayout(false);
            this.flpFilters.ResumeLayout(false);
            this.flpFilters.PerformLayout();
            this.pnlScrollHost.ResumeLayout(false);
            this.pnlScrollHost.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
