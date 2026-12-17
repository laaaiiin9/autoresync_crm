namespace AutoResync.Views.Platform.Tenants
{
    partial class RecoverOwnerForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblOwnerName;
        private System.Windows.Forms.Label lblCurrentEmail;
        private System.Windows.Forms.Label lblLockStatus;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblNewEmail;
        private System.Windows.Forms.TextBox txtNewEmail;
        private System.Windows.Forms.Label lblNewPassword;
        private System.Windows.Forms.TextBox txtNewPassword;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnSave;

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
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblHint = new System.Windows.Forms.Label();
            this.lblLockStatus = new System.Windows.Forms.Label();
            this.lblCurrentEmail = new System.Windows.Forms.Label();
            this.lblOwnerName = new System.Windows.Forms.Label();
            this.lblNewEmail = new System.Windows.Forms.Label();
            this.txtNewEmail = new System.Windows.Forms.TextBox();
            this.lblNewPassword = new System.Windows.Forms.Label();
            this.txtNewPassword = new System.Windows.Forms.TextBox();
            this.lblError = new System.Windows.Forms.Label();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.pnlInfo.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlInfo
            //
            this.pnlInfo.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.pnlInfo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlInfo.Controls.Add(this.lblHint);
            this.pnlInfo.Controls.Add(this.lblLockStatus);
            this.pnlInfo.Controls.Add(this.lblCurrentEmail);
            this.pnlInfo.Controls.Add(this.lblOwnerName);
            this.pnlInfo.Location = new System.Drawing.Point(24, 20);
            this.pnlInfo.Name = "pnlInfo";
            this.pnlInfo.Size = new System.Drawing.Size(454, 108);
            this.pnlInfo.TabIndex = 0;
            //
            // lblOwnerName
            //
            this.lblOwnerName.AutoSize = true;
            this.lblOwnerName.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblOwnerName.Location = new System.Drawing.Point(12, 10);
            this.lblOwnerName.Name = "lblOwnerName";
            this.lblOwnerName.Size = new System.Drawing.Size(124, 17);
            this.lblOwnerName.TabIndex = 0;
            this.lblOwnerName.Text = "Owner: Full Name";
            //
            // lblCurrentEmail
            //
            this.lblCurrentEmail.AutoSize = true;
            this.lblCurrentEmail.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblCurrentEmail.Location = new System.Drawing.Point(12, 34);
            this.lblCurrentEmail.Name = "lblCurrentEmail";
            this.lblCurrentEmail.Size = new System.Drawing.Size(224, 17);
            this.lblCurrentEmail.TabIndex = 1;
            this.lblCurrentEmail.Text = "Current Login Email: owner@shop.com";
            //
            // lblLockStatus
            //
            this.lblLockStatus.AutoSize = true;
            this.lblLockStatus.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblLockStatus.ForeColor = System.Drawing.Color.FromArgb(46, 158, 107);
            this.lblLockStatus.Location = new System.Drawing.Point(12, 58);
            this.lblLockStatus.Name = "lblLockStatus";
            this.lblLockStatus.Size = new System.Drawing.Size(218, 15);
            this.lblLockStatus.TabIndex = 2;
            this.lblLockStatus.Text = "Lockout Status: Active (not locked out)";
            //
            // lblHint
            //
            this.lblHint.AutoSize = true;
            this.lblHint.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Italic);
            this.lblHint.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblHint.Location = new System.Drawing.Point(12, 82);
            this.lblHint.Name = "lblHint";
            this.lblHint.Size = new System.Drawing.Size(390, 13);
            this.lblHint.TabIndex = 3;
            this.lblHint.Text = "Verify the email above. Leave either field blank if you only need to update one.";
            //
            // lblNewEmail
            //
            this.lblNewEmail.AutoSize = true;
            this.lblNewEmail.Location = new System.Drawing.Point(24, 144);
            this.lblNewEmail.Name = "lblNewEmail";
            this.lblNewEmail.Size = new System.Drawing.Size(432, 17);
            this.lblNewEmail.TabIndex = 1;
            this.lblNewEmail.Text = "New Login Email (optional  -  updates AccountDirectory, User & Employee)";
            //
            // txtNewEmail
            //
            this.txtNewEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtNewEmail.Location = new System.Drawing.Point(24, 166);
            this.txtNewEmail.Name = "txtNewEmail";
            this.txtNewEmail.Size = new System.Drawing.Size(454, 24);
            this.txtNewEmail.TabIndex = 2;
            //
            // lblNewPassword
            //
            this.lblNewPassword.AutoSize = true;
            this.lblNewPassword.Location = new System.Drawing.Point(24, 206);
            this.lblNewPassword.Name = "lblNewPassword";
            this.lblNewPassword.Size = new System.Drawing.Size(404, 17);
            this.lblNewPassword.TabIndex = 3;
            this.lblNewPassword.Text = "New Password (optional  -  min 8 chars, clears any failed-login lockout)";
            //
            // txtNewPassword
            //
            this.txtNewPassword.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtNewPassword.Location = new System.Drawing.Point(24, 228);
            this.txtNewPassword.Name = "txtNewPassword";
            this.txtNewPassword.Size = new System.Drawing.Size(454, 24);
            this.txtNewPassword.TabIndex = 4;
            this.txtNewPassword.UseSystemPasswordChar = true;
            //
            // lblError
            //
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.lblError.Location = new System.Drawing.Point(24, 264);
            this.lblError.Name = "lblError";
            this.lblError.Size = new System.Drawing.Size(454, 34);
            this.lblError.TabIndex = 5;
            //
            // btnCancel
            //
            this.btnCancel.BackColor = System.Drawing.Color.White;
            this.btnCancel.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCancel.Location = new System.Drawing.Point(244, 314);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(100, 34);
            this.btnCancel.TabIndex = 6;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            //
            // btnSave
            //
            this.btnSave.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnSave.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSave.FlatAppearance.BorderSize = 0;
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSave.ForeColor = System.Drawing.Color.White;
            this.btnSave.Location = new System.Drawing.Point(352, 314);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(126, 34);
            this.btnSave.TabIndex = 7;
            this.btnSave.Text = "Save Recovery";
            this.btnSave.UseVisualStyleBackColor = false;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            //
            // RecoverOwnerForm
            //
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(504, 370);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.txtNewPassword);
            this.Controls.Add(this.lblNewPassword);
            this.Controls.Add(this.txtNewEmail);
            this.Controls.Add(this.lblNewEmail);
            this.Controls.Add(this.pnlInfo);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "RecoverOwnerForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Recover Owner Account";
            this.pnlInfo.ResumeLayout(false);
            this.pnlInfo.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
