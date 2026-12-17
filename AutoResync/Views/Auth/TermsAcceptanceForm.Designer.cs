namespace AutoResync.Views.Auth
{
    partial class TermsAcceptanceForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Panel pnlBody;
        private System.Windows.Forms.Label lblPrompt;
        private System.Windows.Forms.TextBox txtContent;
        private System.Windows.Forms.Panel pnlFooter;
        private System.Windows.Forms.CheckBox chkAgree;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnAccept;
        private System.Windows.Forms.Button btnDecline;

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
            this.lblVersion = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.pnlBody = new System.Windows.Forms.Panel();
            this.txtContent = new System.Windows.Forms.TextBox();
            this.lblPrompt = new System.Windows.Forms.Label();
            this.pnlFooter = new System.Windows.Forms.Panel();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnAccept = new System.Windows.Forms.Button();
            this.btnDecline = new System.Windows.Forms.Button();
            this.lblError = new System.Windows.Forms.Label();
            this.chkAgree = new System.Windows.Forms.CheckBox();
            this.pnlHeader.SuspendLayout();
            this.pnlBody.SuspendLayout();
            this.pnlFooter.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlHeader
            //
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Controls.Add(this.lblVersion);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Padding = new System.Windows.Forms.Padding(22, 14, 22, 12);
            this.pnlHeader.Size = new System.Drawing.Size(624, 76);
            this.pnlHeader.TabIndex = 0;
            //
            // lblVersion
            //
            this.lblVersion.AutoSize = true;
            this.lblVersion.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblVersion.ForeColor = System.Drawing.Color.FromArgb(219, 234, 254);
            this.lblVersion.Location = new System.Drawing.Point(22, 12);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(166, 15);
            this.lblVersion.TabIndex = 0;
            this.lblVersion.Text = "TERMS & CONDITIONS  \u2022  v1.0";
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 13.5F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location = new System.Drawing.Point(22, 34);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(256, 25);
            this.lblTitle.TabIndex = 1;
            this.lblTitle.Text = "Platform Terms & Conditions";
            //
            // pnlBody
            //
            this.pnlBody.BackColor = System.Drawing.Color.White;
            this.pnlBody.Controls.Add(this.txtContent);
            this.pnlBody.Controls.Add(this.lblPrompt);
            this.pnlBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBody.Location = new System.Drawing.Point(0, 76);
            this.pnlBody.Name = "pnlBody";
            this.pnlBody.Padding = new System.Windows.Forms.Padding(22, 16, 22, 10);
            this.pnlBody.Size = new System.Drawing.Size(624, 327);
            this.pnlBody.TabIndex = 1;
            //
            // lblPrompt
            //
            this.lblPrompt.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPrompt.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblPrompt.Location = new System.Drawing.Point(22, 16);
            this.lblPrompt.Name = "lblPrompt";
            this.lblPrompt.Size = new System.Drawing.Size(580, 26);
            this.lblPrompt.TabIndex = 0;
            this.lblPrompt.Text = "Please review and accept the updated Terms & Conditions to continue using AutoResync.";
            //
            // txtContent
            //
            this.txtContent.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.txtContent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtContent.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.txtContent.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.txtContent.Location = new System.Drawing.Point(22, 42);
            this.txtContent.Multiline = true;
            this.txtContent.Name = "txtContent";
            this.txtContent.ReadOnly = true;
            this.txtContent.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtContent.Size = new System.Drawing.Size(580, 275);
            this.txtContent.TabIndex = 1;
            //
            // pnlFooter
            //
            this.pnlFooter.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.pnlFooter.Controls.Add(this.flpButtons);
            this.pnlFooter.Controls.Add(this.lblError);
            this.pnlFooter.Controls.Add(this.chkAgree);
            this.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlFooter.Location = new System.Drawing.Point(0, 403);
            this.pnlFooter.Name = "pnlFooter";
            this.pnlFooter.Padding = new System.Windows.Forms.Padding(22, 12, 22, 12);
            this.pnlFooter.Size = new System.Drawing.Size(624, 118);
            this.pnlFooter.TabIndex = 2;
            this.pnlFooter.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlFooter_Paint);
            //
            // chkAgree
            //
            this.chkAgree.AutoSize = true;
            this.chkAgree.Dock = System.Windows.Forms.DockStyle.Top;
            this.chkAgree.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.chkAgree.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.chkAgree.Location = new System.Drawing.Point(22, 12);
            this.chkAgree.Name = "chkAgree";
            this.chkAgree.Size = new System.Drawing.Size(580, 21);
            this.chkAgree.TabIndex = 0;
            this.chkAgree.Text = "I have read and agree to the Terms & Conditions";
            this.chkAgree.UseVisualStyleBackColor = true;
            this.chkAgree.CheckedChanged += new System.EventHandler(this.chkAgree_CheckedChanged);
            //
            // lblError
            //
            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.lblError.Location = new System.Drawing.Point(22, 33);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.lblError.Size = new System.Drawing.Size(580, 20);
            this.lblError.TabIndex = 1;
            //
            // flpButtons
            //
            this.flpButtons.BackColor = System.Drawing.Color.Transparent;
            this.flpButtons.Controls.Add(this.btnAccept);
            this.flpButtons.Controls.Add(this.btnDecline);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Location = new System.Drawing.Point(22, 64);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Padding = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.flpButtons.Size = new System.Drawing.Size(580, 42);
            this.flpButtons.TabIndex = 2;
            this.flpButtons.WrapContents = false;
            //
            // btnAccept
            //
            this.btnAccept.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnAccept.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAccept.Enabled = false;
            this.btnAccept.FlatAppearance.BorderSize = 0;
            this.btnAccept.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAccept.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAccept.ForeColor = System.Drawing.Color.White;
            this.btnAccept.Location = new System.Drawing.Point(424, 4);
            this.btnAccept.Margin = new System.Windows.Forms.Padding(10, 0, 0, 0);
            this.btnAccept.Name = "btnAccept";
            this.btnAccept.Size = new System.Drawing.Size(156, 36);
            this.btnAccept.TabIndex = 0;
            this.btnAccept.Text = "Accept & Continue";
            this.btnAccept.UseVisualStyleBackColor = false;
            this.btnAccept.Click += new System.EventHandler(this.btnAccept_Click);
            //
            // btnDecline
            //
            this.btnDecline.BackColor = System.Drawing.Color.White;
            this.btnDecline.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDecline.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnDecline.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDecline.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnDecline.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnDecline.Location = new System.Drawing.Point(266, 4);
            this.btnDecline.Margin = new System.Windows.Forms.Padding(0);
            this.btnDecline.Name = "btnDecline";
            this.btnDecline.Size = new System.Drawing.Size(148, 36);
            this.btnDecline.TabIndex = 1;
            this.btnDecline.Text = "Decline (Sign Out)";
            this.btnDecline.UseVisualStyleBackColor = false;
            this.btnDecline.Click += new System.EventHandler(this.btnDecline_Click);
            //
            // TermsAcceptanceForm
            //
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(624, 521);
            this.ControlBox = false;
            this.Controls.Add(this.pnlBody);
            this.Controls.Add(this.pnlFooter);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "TermsAcceptanceForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Terms & Conditions";
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlBody.ResumeLayout(false);
            this.pnlBody.PerformLayout();
            this.pnlFooter.ResumeLayout(false);
            this.pnlFooter.PerformLayout();
            this.flpButtons.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
