namespace AutoResync.Views.Tenant.Loyalty
{
    partial class RetentionPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.FlowLayoutPanel flpBiStrip;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabLoyalty;
        private System.Windows.Forms.TabPage tabCustomers;
        private System.Windows.Forms.TabPage tabDiscounts;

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
            this.flpBiStrip = new System.Windows.Forms.FlowLayoutPanel();
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabLoyalty = new System.Windows.Forms.TabPage();
            this.tabCustomers = new System.Windows.Forms.TabPage();
            this.tabDiscounts = new System.Windows.Forms.TabPage();
            this.pnlHeader.SuspendLayout();
            this.tabControl.SuspendLayout();
            this.SuspendLayout();

            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(952, 56);
            this.pnlHeader.TabIndex = 0;

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(346, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Customer Retention";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(582, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Review live retention BI metrics, propose BI-backed loyalty & discount strategies, and manage customer rewards.";

            this.flpBiStrip.AutoSize = true;
            this.flpBiStrip.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpBiStrip.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpBiStrip.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpBiStrip.Location = new System.Drawing.Point(24, 74);
            this.flpBiStrip.MinimumSize = new System.Drawing.Size(0, 92);
            this.flpBiStrip.Name = "flpBiStrip";
            this.flpBiStrip.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this.flpBiStrip.Size = new System.Drawing.Size(952, 92);
            this.flpBiStrip.TabIndex = 1;

            this.tabControl.Controls.Add(this.tabLoyalty);
            this.tabControl.Controls.Add(this.tabCustomers);
            this.tabControl.Controls.Add(this.tabDiscounts);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabControl.Location = new System.Drawing.Point(24, 166);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(952, 472);
            this.tabControl.TabIndex = 2;

            this.tabLoyalty.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.tabLoyalty.Location = new System.Drawing.Point(4, 26);
            this.tabLoyalty.Name = "tabLoyalty";
            this.tabLoyalty.Size = new System.Drawing.Size(944, 442);
            this.tabLoyalty.TabIndex = 0;
            this.tabLoyalty.Text = "Loyalty Programs";

            this.tabCustomers.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.tabCustomers.Location = new System.Drawing.Point(4, 26);
            this.tabCustomers.Name = "tabCustomers";
            this.tabCustomers.Size = new System.Drawing.Size(944, 442);
            this.tabCustomers.TabIndex = 1;
            this.tabCustomers.Text = "Customers";

            this.tabDiscounts.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.tabDiscounts.Location = new System.Drawing.Point(4, 26);
            this.tabDiscounts.Name = "tabDiscounts";
            this.tabDiscounts.Size = new System.Drawing.Size(944, 442);
            this.tabDiscounts.TabIndex = 2;
            this.tabDiscounts.Text = "Discount Management";

            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.flpBiStrip);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "RetentionPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.tabControl.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
