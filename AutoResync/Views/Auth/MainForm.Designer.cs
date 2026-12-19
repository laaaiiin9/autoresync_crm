namespace AutoResync.Views.Auth
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private AutoResync.Controls.Shared.SidebarControl sidebarControl;
        private System.Windows.Forms.Panel pnlMainArea;
        private AutoResync.Controls.Shared.TopHeaderControl topHeaderControl;
        private AutoResync.Controls.Shared.ToastBannerControl toastBannerControl;
        private System.Windows.Forms.Panel pnlContentHost;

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
            this.sidebarControl = new AutoResync.Controls.Shared.SidebarControl();
            this.pnlMainArea = new System.Windows.Forms.Panel();
            this.pnlContentHost = new System.Windows.Forms.Panel();
            this.toastBannerControl = new AutoResync.Controls.Shared.ToastBannerControl();
            this.topHeaderControl = new AutoResync.Controls.Shared.TopHeaderControl();
            this.pnlMainArea.SuspendLayout();
            this.SuspendLayout();
            //
            // sidebarControl
            //
            this.sidebarControl.BackColor = System.Drawing.Color.White;
            this.sidebarControl.Dock = System.Windows.Forms.DockStyle.Left;
            this.sidebarControl.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.sidebarControl.Location = new System.Drawing.Point(0, 0);
            this.sidebarControl.Name = "sidebarControl";
            this.sidebarControl.Size = new System.Drawing.Size(236, 741);
            this.sidebarControl.TabIndex = 0;
            //
            // pnlMainArea
            //
            this.pnlMainArea.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlMainArea.Controls.Add(this.pnlContentHost);
            this.pnlMainArea.Controls.Add(this.toastBannerControl);
            this.pnlMainArea.Controls.Add(this.topHeaderControl);
            this.pnlMainArea.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMainArea.Location = new System.Drawing.Point(236, 0);
            this.pnlMainArea.Name = "pnlMainArea";
            this.pnlMainArea.Size = new System.Drawing.Size(1028, 741);
            this.pnlMainArea.TabIndex = 1;
            //
            // pnlContentHost
            //
            this.pnlContentHost.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlContentHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContentHost.Location = new System.Drawing.Point(0, 54);
            this.pnlContentHost.Name = "pnlContentHost";
            this.pnlContentHost.Size = new System.Drawing.Size(1028, 687);
            this.pnlContentHost.TabIndex = 2;
            //
            // toastBannerControl
            //
            this.toastBannerControl.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.toastBannerControl.Dock = System.Windows.Forms.DockStyle.Top;
            this.toastBannerControl.Location = new System.Drawing.Point(0, 54);
            this.toastBannerControl.Name = "toastBannerControl";
            this.toastBannerControl.Padding = new System.Windows.Forms.Padding(20, 8, 12, 8);
            this.toastBannerControl.Size = new System.Drawing.Size(1028, 40);
            this.toastBannerControl.TabIndex = 1;
            this.toastBannerControl.Visible = false;
            //
            // topHeaderControl
            //
            this.topHeaderControl.BackColor = System.Drawing.Color.White;
            this.topHeaderControl.Dock = System.Windows.Forms.DockStyle.Top;
            this.topHeaderControl.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.topHeaderControl.Location = new System.Drawing.Point(0, 0);
            this.topHeaderControl.Name = "topHeaderControl";
            this.topHeaderControl.Padding = new System.Windows.Forms.Padding(20, 0, 20, 0);
            this.topHeaderControl.Size = new System.Drawing.Size(1028, 54);
            this.topHeaderControl.TabIndex = 0;
            //
            // MainForm
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.ClientSize = new System.Drawing.Size(1320, 780);
            this.Controls.Add(this.pnlMainArea);
            this.Controls.Add(this.sidebarControl);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.MinimumSize = new System.Drawing.Size(1200, 720);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "AutoResync";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.pnlMainArea.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
