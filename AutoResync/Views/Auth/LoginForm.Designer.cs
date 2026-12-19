namespace AutoResync.Views.Auth
{
    partial class LoginForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlCard;
        private System.Windows.Forms.TableLayoutPanel tlpCard;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label lblEmailError;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TableLayoutPanel tlpPasswordRow;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Button btnTogglePassword;
        private System.Windows.Forms.Label lblCapsLock;
        private System.Windows.Forms.Label lblPasswordError;
        private System.Windows.Forms.TableLayoutPanel tlpOptionsRow;
        private System.Windows.Forms.CheckBox chkRememberMe;
        private System.Windows.Forms.LinkLabel lnkForgotPassword;
        private System.Windows.Forms.Button btnSignIn;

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
            this.pnlCard = new System.Windows.Forms.Panel();
            this.tlpCard = new System.Windows.Forms.TableLayoutPanel();
            this.lblBrand = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblError = new System.Windows.Forms.Label();
            this.lblEmail = new System.Windows.Forms.Label();
            this.txtEmail = new System.Windows.Forms.TextBox();
            this.lblEmailError = new System.Windows.Forms.Label();
            this.lblPassword = new System.Windows.Forms.Label();
            this.tlpPasswordRow = new System.Windows.Forms.TableLayoutPanel();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.btnTogglePassword = new System.Windows.Forms.Button();
            this.lblCapsLock = new System.Windows.Forms.Label();
            this.lblPasswordError = new System.Windows.Forms.Label();
            this.tlpOptionsRow = new System.Windows.Forms.TableLayoutPanel();
            this.chkRememberMe = new System.Windows.Forms.CheckBox();
            this.lnkForgotPassword = new System.Windows.Forms.LinkLabel();
            this.btnSignIn = new System.Windows.Forms.Button();
            this.pnlCard.SuspendLayout();
            this.tlpCard.SuspendLayout();
            this.tlpPasswordRow.SuspendLayout();
            this.tlpOptionsRow.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlCard
            //
            this.pnlCard.BackColor = System.Drawing.Color.White;
            this.pnlCard.Controls.Add(this.tlpCard);
            this.pnlCard.Location = new System.Drawing.Point(56, 36);
            this.pnlCard.Name = "pnlCard";
            this.pnlCard.Padding = new System.Windows.Forms.Padding(32, 28, 32, 28);
            this.pnlCard.Size = new System.Drawing.Size(430, 446);
            this.pnlCard.TabIndex = 0;
            this.pnlCard.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlCard_Paint);
            //
            // tlpCard
            //
            this.tlpCard.BackColor = System.Drawing.Color.Transparent;
            this.tlpCard.ColumnCount = 1;
            this.tlpCard.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpCard.Controls.Add(this.lblBrand, 0, 0);
            this.tlpCard.Controls.Add(this.lblSubtitle, 0, 1);
            this.tlpCard.Controls.Add(this.lblError, 0, 2);
            this.tlpCard.Controls.Add(this.lblEmail, 0, 3);
            this.tlpCard.Controls.Add(this.txtEmail, 0, 4);
            this.tlpCard.Controls.Add(this.lblEmailError, 0, 5);
            this.tlpCard.Controls.Add(this.lblPassword, 0, 6);
            this.tlpCard.Controls.Add(this.tlpPasswordRow, 0, 7);
            this.tlpCard.Controls.Add(this.lblCapsLock, 0, 8);
            this.tlpCard.Controls.Add(this.lblPasswordError, 0, 9);
            this.tlpCard.Controls.Add(this.tlpOptionsRow, 0, 10);
            this.tlpCard.Controls.Add(this.btnSignIn, 0, 11);
            this.tlpCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpCard.Name = "tlpCard";
            this.tlpCard.RowCount = 13;
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.tlpCard.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpCard.TabIndex = 0;
            //
            // lblBrand
            //
            this.lblBrand.AutoSize = true;
            this.lblBrand.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblBrand.ForeColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.lblBrand.Margin = new System.Windows.Forms.Padding(0, 0, 0, 2);
            this.lblBrand.Name = "lblBrand";
            this.lblBrand.TabIndex = 0;
            this.lblBrand.Text = "AutoResync";
            //
            // lblSubtitle
            //
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(74, 96, 114);
            this.lblSubtitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 14);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Sign in to your AutoResync workspace";
            //
            // lblError
            //
            this.lblError.AutoSize = true;
            this.lblError.BackColor = System.Drawing.Color.FromArgb(253, 236, 236);
            this.lblError.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblError.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(153, 43, 43);
            this.lblError.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.lblError.MaximumSize = new System.Drawing.Size(376, 0);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(10, 8, 10, 8);
            this.lblError.TabIndex = 2;
            this.lblError.Visible = false;
            //
            // lblEmail
            //
            this.lblEmail.AutoSize = true;
            this.lblEmail.Font = new System.Drawing.Font("Segoe UI", 9.25F, System.Drawing.FontStyle.Bold);
            this.lblEmail.ForeColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.lblEmail.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.lblEmail.Name = "lblEmail";
            this.lblEmail.TabIndex = 3;
            this.lblEmail.Text = "Email Address *";
            //
            // txtEmail
            //
            this.txtEmail.AccessibleName = "Email Address";
            this.txtEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtEmail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtEmail.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtEmail.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.txtEmail.Name = "txtEmail";
            this.txtEmail.TabIndex = 4;
            this.txtEmail.TextChanged += new System.EventHandler(this.txtEmail_TextChanged);
            this.txtEmail.Validating += new System.ComponentModel.CancelEventHandler(this.txtEmail_Validating);
            //
            // lblEmailError
            //
            this.lblEmailError.AutoSize = true;
            this.lblEmailError.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblEmailError.ForeColor = System.Drawing.Color.FromArgb(248, 113, 113);
            this.lblEmailError.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.lblEmailError.Name = "lblEmailError";
            this.lblEmailError.TabIndex = 5;
            this.lblEmailError.Visible = false;
            //
            // lblPassword
            //
            this.lblPassword.AutoSize = true;
            this.lblPassword.Font = new System.Drawing.Font("Segoe UI", 9.25F, System.Drawing.FontStyle.Bold);
            this.lblPassword.ForeColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.lblPassword.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.lblPassword.Name = "lblPassword";
            this.lblPassword.TabIndex = 6;
            this.lblPassword.Text = "Password *";
            //
            // tlpPasswordRow
            //
            this.tlpPasswordRow.AutoSize = true;
            this.tlpPasswordRow.ColumnCount = 2;
            this.tlpPasswordRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpPasswordRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpPasswordRow.Controls.Add(this.txtPassword, 0, 0);
            this.tlpPasswordRow.Controls.Add(this.btnTogglePassword, 1, 0);
            this.tlpPasswordRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpPasswordRow.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.tlpPasswordRow.Name = "tlpPasswordRow";
            this.tlpPasswordRow.RowCount = 1;
            this.tlpPasswordRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpPasswordRow.TabIndex = 7;
            //
            // txtPassword
            //
            this.txtPassword.AccessibleName = "Password";
            this.txtPassword.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtPassword.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtPassword.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtPassword.Name = "txtPassword";
            this.txtPassword.TabIndex = 0;
            this.txtPassword.UseSystemPasswordChar = true;
            this.txtPassword.Enter += new System.EventHandler(this.txtPassword_CapsCheck);
            this.txtPassword.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtPassword_KeyEvent);
            this.txtPassword.KeyUp += new System.Windows.Forms.KeyEventHandler(this.txtPassword_KeyEvent);
            this.txtPassword.TextChanged += new System.EventHandler(this.txtPassword_TextChanged);
            this.txtPassword.Validating += new System.ComponentModel.CancelEventHandler(this.txtPassword_Validating);
            //
            // btnTogglePassword
            //
            this.btnTogglePassword.AccessibleName = "Show or hide password";
            this.btnTogglePassword.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnTogglePassword.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTogglePassword.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnTogglePassword.Margin = new System.Windows.Forms.Padding(0);
            this.btnTogglePassword.Name = "btnTogglePassword";
            this.btnTogglePassword.Size = new System.Drawing.Size(64, 27);
            this.btnTogglePassword.TabIndex = 1;
            this.btnTogglePassword.Text = "Show";
            this.btnTogglePassword.Click += new System.EventHandler(this.btnTogglePassword_Click);
            //
            // lblCapsLock
            //
            this.lblCapsLock.AutoSize = true;
            this.lblCapsLock.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold);
            this.lblCapsLock.ForeColor = System.Drawing.Color.FromArgb(251, 191, 36);
            this.lblCapsLock.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.lblCapsLock.Name = "lblCapsLock";
            this.lblCapsLock.TabIndex = 8;
            this.lblCapsLock.Visible = false;
            //
            // lblPasswordError
            //
            this.lblPasswordError.AutoSize = true;
            this.lblPasswordError.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblPasswordError.ForeColor = System.Drawing.Color.FromArgb(248, 113, 113);
            this.lblPasswordError.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.lblPasswordError.Name = "lblPasswordError";
            this.lblPasswordError.TabIndex = 9;
            this.lblPasswordError.Visible = false;
            //
            // tlpOptionsRow
            //
            this.tlpOptionsRow.AutoSize = true;
            this.tlpOptionsRow.ColumnCount = 2;
            this.tlpOptionsRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 55F));
            this.tlpOptionsRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 45F));
            this.tlpOptionsRow.Controls.Add(this.chkRememberMe, 0, 0);
            this.tlpOptionsRow.Controls.Add(this.lnkForgotPassword, 1, 0);
            this.tlpOptionsRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpOptionsRow.Margin = new System.Windows.Forms.Padding(0, 8, 0, 18);
            this.tlpOptionsRow.Name = "tlpOptionsRow";
            this.tlpOptionsRow.RowCount = 1;
            this.tlpOptionsRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpOptionsRow.TabIndex = 10;
            //
            // chkRememberMe
            //
            this.chkRememberMe.AccessibleName = "Remember me";
            this.chkRememberMe.AutoSize = true;
            this.chkRememberMe.ForeColor = System.Drawing.Color.FromArgb(148, 163, 184);
            this.chkRememberMe.Margin = new System.Windows.Forms.Padding(0);
            this.chkRememberMe.Name = "chkRememberMe";
            this.chkRememberMe.TabIndex = 0;
            this.chkRememberMe.Text = "Remember me";
            this.chkRememberMe.UseVisualStyleBackColor = true;
            //
            // lnkForgotPassword
            //
            this.lnkForgotPassword.AccessibleName = "Forgot password";
            this.lnkForgotPassword.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.lnkForgotPassword.AutoSize = true;
            this.lnkForgotPassword.LinkColor = System.Drawing.Color.FromArgb(96, 165, 250);
            this.lnkForgotPassword.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.lnkForgotPassword.Name = "lnkForgotPassword";
            this.lnkForgotPassword.TabIndex = 1;
            this.lnkForgotPassword.TabStop = true;
            this.lnkForgotPassword.Text = "Forgot password?";
            this.lnkForgotPassword.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkForgotPassword_LinkClicked);
            //
            // btnSignIn
            //
            this.btnSignIn.AccessibleName = "Sign In";
            this.btnSignIn.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnSignIn.BackColor = System.Drawing.Color.FromArgb(45, 79, 102);
            this.btnSignIn.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSignIn.FlatAppearance.BorderSize = 0;
            this.btnSignIn.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(35, 64, 84);
            this.btnSignIn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSignIn.Font = new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold);
            this.btnSignIn.ForeColor = System.Drawing.Color.White;
            this.btnSignIn.Height = 40;
            this.btnSignIn.Margin = new System.Windows.Forms.Padding(0, 6, 0, 4);
            this.btnSignIn.Name = "btnSignIn";
            this.btnSignIn.Size = new System.Drawing.Size(220, 40);
            this.btnSignIn.TabIndex = 11;
            this.btnSignIn.Text = "Sign In";
            this.btnSignIn.UseVisualStyleBackColor = false;
            this.btnSignIn.Click += new System.EventHandler(this.btnSignIn_Click);
            //
            // LoginForm
            //
            this.AcceptButton = this.btnSignIn;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.ClientSize = new System.Drawing.Size(560, 580);
            this.Controls.Add(this.pnlCard);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.MinimumSize = new System.Drawing.Size(500, 560);
            this.Name = "LoginForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "AutoResync - Sign In";
            this.Activated += new System.EventHandler(this.LoginForm_Activated);
            this.Load += new System.EventHandler(this.LoginForm_Load);
            this.Shown += new System.EventHandler(this.LoginForm_Shown);
            this.Resize += new System.EventHandler(this.LoginForm_Resize);
            this.pnlCard.ResumeLayout(false);
            this.tlpCard.ResumeLayout(false);
            this.tlpCard.PerformLayout();
            this.tlpPasswordRow.ResumeLayout(false);
            this.tlpPasswordRow.PerformLayout();
            this.tlpOptionsRow.ResumeLayout(false);
            this.tlpOptionsRow.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
