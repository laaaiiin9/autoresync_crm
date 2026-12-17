namespace AutoResync.Controls.Shared
{
    partial class TopHeaderControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.FlowLayoutPanel flpRight;
        private System.Windows.Forms.Button btnUserProfile;
        private System.Windows.Forms.ContextMenuStrip profileMenu;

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
            this.flpRight = new System.Windows.Forms.FlowLayoutPanel();
            this.btnUserProfile = new System.Windows.Forms.Button();
            this.profileMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.flpRight.SuspendLayout();
            this.SuspendLayout();
            //
            // flpRight
            //
            this.flpRight.AutoSize = true;
            this.flpRight.BackColor = System.Drawing.Color.White;
            this.flpRight.Controls.Add(this.btnUserProfile);
            this.flpRight.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpRight.Location = new System.Drawing.Point(680, 0);
            this.flpRight.Name = "flpRight";
            this.flpRight.Padding = new System.Windows.Forms.Padding(0, 11, 0, 0);
            this.flpRight.Size = new System.Drawing.Size(100, 54);
            this.flpRight.TabIndex = 0;
            this.flpRight.WrapContents = false;
            //
            // btnUserProfile
            //
            this.btnUserProfile.AutoSize = true;
            this.btnUserProfile.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.btnUserProfile.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnUserProfile.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnUserProfile.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnUserProfile.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.btnUserProfile.Location = new System.Drawing.Point(3, 14);
            this.btnUserProfile.Name = "btnUserProfile";
            this.btnUserProfile.Padding = new System.Windows.Forms.Padding(10, 0, 10, 0);
            this.btnUserProfile.Size = new System.Drawing.Size(94, 32);
            this.btnUserProfile.TabIndex = 0;
            this.btnUserProfile.Text = "User  \u25BE";
            this.btnUserProfile.UseVisualStyleBackColor = false;
            this.btnUserProfile.Click += new System.EventHandler(this.btnUserProfile_Click);
            //
            // profileMenu
            //
            this.profileMenu.Name = "profileMenu";
            this.profileMenu.Size = new System.Drawing.Size(61, 4);
            //
            // TopHeaderControl
            //
            this.BackColor = System.Drawing.Color.White;
            this.Controls.Add(this.flpRight);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "TopHeaderControl";
            this.Padding = new System.Windows.Forms.Padding(20, 0, 20, 0);
            this.Size = new System.Drawing.Size(800, 54);
            this.Load += new System.EventHandler(this.TopHeaderControl_Load);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.TopHeaderControl_Paint);
            this.flpRight.ResumeLayout(false);
            this.flpRight.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
