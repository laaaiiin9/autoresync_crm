namespace AutoResync.Controls.Shared
{
    partial class SidebarControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlBrand;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.Button btnToggle;
        private System.Windows.Forms.Panel pnlNavScroll;
        private System.Windows.Forms.Panel pnlFooter;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.ToolTip toolTipMain;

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
            this.components = new System.ComponentModel.Container();
            this.pnlBrand = new System.Windows.Forms.Panel();
            this.lblBrand = new System.Windows.Forms.Label();
            this.btnToggle = new System.Windows.Forms.Button();
            this.pnlNavScroll = new System.Windows.Forms.Panel();
            this.pnlFooter = new System.Windows.Forms.Panel();
            this.btnLogout = new System.Windows.Forms.Button();
            this.toolTipMain = new System.Windows.Forms.ToolTip(this.components);
            this.pnlBrand.SuspendLayout();
            this.pnlFooter.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlBrand
            //
            this.pnlBrand.BackColor = System.Drawing.Color.White;
            this.pnlBrand.Controls.Add(this.lblBrand);
            this.pnlBrand.Controls.Add(this.btnToggle);
            this.pnlBrand.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlBrand.Location = new System.Drawing.Point(0, 0);
            this.pnlBrand.Name = "pnlBrand";
            this.pnlBrand.Padding = new System.Windows.Forms.Padding(14, 12, 10, 12);
            this.pnlBrand.Size = new System.Drawing.Size(236, 60);
            this.pnlBrand.TabIndex = 0;
            this.pnlBrand.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlBrand_Paint);
            //
            // lblBrand
            //
            this.lblBrand.AutoSize = true;
            this.lblBrand.Font = new System.Drawing.Font("Segoe UI", 13.5F, System.Drawing.FontStyle.Bold);
            this.lblBrand.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblBrand.Location = new System.Drawing.Point(14, 16);
            this.lblBrand.Name = "lblBrand";
            this.lblBrand.Size = new System.Drawing.Size(116, 25);
            this.lblBrand.TabIndex = 0;
            this.lblBrand.Text = "AutoResync";
            //
            // btnToggle
            //
            this.btnToggle.BackColor = System.Drawing.Color.White;
            this.btnToggle.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnToggle.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnToggle.FlatAppearance.BorderSize = 0;
            this.btnToggle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnToggle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.btnToggle.Location = new System.Drawing.Point(192, 12);
            this.btnToggle.Name = "btnToggle";
            this.btnToggle.Size = new System.Drawing.Size(34, 36);
            this.btnToggle.TabIndex = 1;
            this.btnToggle.Text = "\uE700";
            this.toolTipMain.SetToolTip(this.btnToggle, "Collapse / Expand sidebar");
            this.btnToggle.UseVisualStyleBackColor = false;
            this.btnToggle.Click += new System.EventHandler(this.btnToggle_Click);
            //
            // pnlNavScroll
            //
            this.pnlNavScroll.AutoScroll = true;
            this.pnlNavScroll.BackColor = System.Drawing.Color.White;
            this.pnlNavScroll.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlNavScroll.Location = new System.Drawing.Point(0, 60);
            this.pnlNavScroll.Name = "pnlNavScroll";
            this.pnlNavScroll.Padding = new System.Windows.Forms.Padding(8, 10, 8, 10);
            this.pnlNavScroll.Size = new System.Drawing.Size(236, 484);
            this.pnlNavScroll.TabIndex = 2;
            //
            // pnlFooter
            //
            this.pnlFooter.BackColor = System.Drawing.Color.White;
            this.pnlFooter.Controls.Add(this.btnLogout);
            this.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlFooter.Location = new System.Drawing.Point(0, 544);
            this.pnlFooter.Name = "pnlFooter";
            this.pnlFooter.Padding = new System.Windows.Forms.Padding(8);
            this.pnlFooter.Size = new System.Drawing.Size(236, 56);
            this.pnlFooter.TabIndex = 1;
            this.pnlFooter.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlFooter_Paint);
            //
            // btnLogout
            //
            this.btnLogout.BackColor = System.Drawing.Color.White;
            this.btnLogout.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLogout.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnLogout.FlatAppearance.BorderSize = 0;
            this.btnLogout.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(242, 246, 252);
            this.btnLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogout.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnLogout.Location = new System.Drawing.Point(8, 8);
            this.btnLogout.Name = "btnLogout";
            this.btnLogout.Size = new System.Drawing.Size(220, 40);
            this.btnLogout.TabIndex = 0;
            this.btnLogout.Text = "  \uE7E8   Sign Out";
            this.btnLogout.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.toolTipMain.SetToolTip(this.btnLogout, "Sign Out");
            this.btnLogout.UseVisualStyleBackColor = false;
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);
            //
            // SidebarControl
            //
            this.BackColor = System.Drawing.Color.White;
            this.Controls.Add(this.pnlNavScroll);
            this.Controls.Add(this.pnlFooter);
            this.Controls.Add(this.pnlBrand);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "SidebarControl";
            this.Size = new System.Drawing.Size(236, 600);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.SidebarControl_Paint);
            this.pnlBrand.ResumeLayout(false);
            this.pnlBrand.PerformLayout();
            this.pnlFooter.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
