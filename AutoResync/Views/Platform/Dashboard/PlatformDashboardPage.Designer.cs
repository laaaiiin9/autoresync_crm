namespace AutoResync.Views.Platform.Dashboard
{
    partial class PlatformDashboardPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Panel pnlScrollHost;
        private System.Windows.Forms.FlowLayoutPanel flpKpis;
        private System.Windows.Forms.FlowLayoutPanel flpCharts;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblError = new System.Windows.Forms.Label();
            this.pnlScrollHost = new System.Windows.Forms.Panel();
            this.flpCharts = new System.Windows.Forms.FlowLayoutPanel();
            this.flpKpis = new System.Windows.Forms.FlowLayoutPanel();
            this.pnlHeader.SuspendLayout();
            this.pnlScrollHost.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlHeader
            //
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Padding = new System.Windows.Forms.Padding(14, 10, 14, 12);
            this.pnlHeader.Size = new System.Drawing.Size(952, 74);
            this.pnlHeader.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblTitle.Location = new System.Drawing.Point(14, 10);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(122, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Dashboard";
            //
            // lblSubtitle
            //
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblSubtitle.Location = new System.Drawing.Point(16, 44);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(580, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Platform-wide overview of companies, subscriptions, revenue, and growth. Click any KPI or chart for details.";
            //
            // lblError
            //
            this.lblError.BackColor = System.Drawing.Color.FromArgb(254, 242, 242);
            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.lblError.Location = new System.Drawing.Point(24, 74);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.lblError.Size = new System.Drawing.Size(952, 34);
            this.lblError.TabIndex = 1;
            this.lblError.Visible = false;
            //
            // pnlScrollHost
            //
            this.pnlScrollHost.AutoScroll = true;
            this.pnlScrollHost.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlScrollHost.Controls.Add(this.flpCharts);
            this.pnlScrollHost.Controls.Add(this.flpKpis);
            this.pnlScrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlScrollHost.Location = new System.Drawing.Point(24, 108);
            this.pnlScrollHost.Name = "pnlScrollHost";
            this.pnlScrollHost.Padding = new System.Windows.Forms.Padding(6, 14, 6, 18);
            this.pnlScrollHost.Size = new System.Drawing.Size(952, 530);
            this.pnlScrollHost.TabIndex = 2;
            //
            // flpKpis
            //
            this.flpKpis.AutoSize = true;
            this.flpKpis.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpKpis.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpKpis.Location = new System.Drawing.Point(0, 8);
            this.flpKpis.MinimumSize = new System.Drawing.Size(0, 128);
            this.flpKpis.Name = "flpKpis";
            this.flpKpis.Size = new System.Drawing.Size(952, 128);
            this.flpKpis.TabIndex = 0;
            //
            // flpCharts
            //
            this.flpCharts.AutoSize = true;
            this.flpCharts.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpCharts.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpCharts.Location = new System.Drawing.Point(0, 136);
            this.flpCharts.MinimumSize = new System.Drawing.Size(0, 320);
            this.flpCharts.Name = "flpCharts";
            this.flpCharts.Padding = new System.Windows.Forms.Padding(0, 8, 0, 16);
            this.flpCharts.Size = new System.Drawing.Size(952, 320);
            this.flpCharts.TabIndex = 1;
            //
            // PlatformDashboardPage
            //
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.pnlScrollHost);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "PlatformDashboardPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlScrollHost.ResumeLayout(false);
            this.pnlScrollHost.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
