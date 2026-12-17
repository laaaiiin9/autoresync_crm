namespace AutoResync.Controls.Shared
{
    partial class ToastBannerControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblMessage;
        private System.Windows.Forms.Button btnClose;
        private System.Windows.Forms.Timer tmrAutoHide;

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
            this.lblMessage = new System.Windows.Forms.Label();
            this.btnClose = new System.Windows.Forms.Button();
            this.tmrAutoHide = new System.Windows.Forms.Timer(this.components);
            this.SuspendLayout();
            //
            // lblMessage
            //
            this.lblMessage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblMessage.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblMessage.ForeColor = System.Drawing.Color.White;
            this.lblMessage.Location = new System.Drawing.Point(20, 8);
            this.lblMessage.Name = "lblMessage";
            this.lblMessage.Size = new System.Drawing.Size(736, 24);
            this.lblMessage.TabIndex = 0;
            this.lblMessage.Text = "Notification message";
            this.lblMessage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // btnClose
            //
            this.btnClose.BackColor = System.Drawing.Color.Transparent;
            this.btnClose.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnClose.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnClose.FlatAppearance.BorderSize = 0;
            this.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClose.ForeColor = System.Drawing.Color.White;
            this.btnClose.Location = new System.Drawing.Point(756, 8);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(32, 24);
            this.btnClose.TabIndex = 1;
            this.btnClose.Text = "X";
            this.btnClose.UseVisualStyleBackColor = false;
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            //
            // tmrAutoHide
            //
            this.tmrAutoHide.Interval = 4000;
            this.tmrAutoHide.Tick += new System.EventHandler(this.tmrAutoHide_Tick);
            //
            // ToastBannerControl
            //
            this.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.Controls.Add(this.lblMessage);
            this.Controls.Add(this.btnClose);
            this.Name = "ToastBannerControl";
            this.Padding = new System.Windows.Forms.Padding(20, 8, 12, 8);
            this.Size = new System.Drawing.Size(800, 40);
            this.ResumeLayout(false);
        }
    }
}
