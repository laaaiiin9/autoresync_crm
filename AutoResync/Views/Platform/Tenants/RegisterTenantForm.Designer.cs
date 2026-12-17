namespace AutoResync.Views.Platform.Tenants
{
    partial class RegisterTenantForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlScroll;
        private System.Windows.Forms.Label lblSecCompany;
        private System.Windows.Forms.Label lblCompanyName;
        private System.Windows.Forms.TextBox txtCompanyName;
        private System.Windows.Forms.Label lblBusinessEmail;
        private System.Windows.Forms.TextBox txtBusinessEmail;
        private System.Windows.Forms.Label lblContact;
        private AutoResync.Controls.Shared.PhoneInputControl phoneContact;
        private System.Windows.Forms.Label lblAddress;
        private AutoResync.Controls.Shared.AddressInputControl addressInput;
        private System.Windows.Forms.Label lblSecSubscription;
        private System.Windows.Forms.Label lblPlan;
        private System.Windows.Forms.ComboBox cboPlan;
        private System.Windows.Forms.Label lblBilling;
        private System.Windows.Forms.ComboBox cboBilling;
        private System.Windows.Forms.Label lblSecOwner;
        private System.Windows.Forms.Label lblOwnerFirst;
        private System.Windows.Forms.TextBox txtOwnerFirst;
        private System.Windows.Forms.Label lblOwnerLast;
        private System.Windows.Forms.TextBox txtOwnerLast;
        private System.Windows.Forms.Label lblOwnerEmail;
        private System.Windows.Forms.TextBox txtOwnerEmail;
        private System.Windows.Forms.Label lblOwnerPassword;
        private System.Windows.Forms.TextBox txtOwnerPassword;
        private System.Windows.Forms.Panel pnlFooter;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnProvision;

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
            this.pnlScroll = new System.Windows.Forms.Panel();
            this.txtOwnerPassword = new System.Windows.Forms.TextBox();
            this.lblOwnerPassword = new System.Windows.Forms.Label();
            this.txtOwnerEmail = new System.Windows.Forms.TextBox();
            this.lblOwnerEmail = new System.Windows.Forms.Label();
            this.txtOwnerLast = new System.Windows.Forms.TextBox();
            this.lblOwnerLast = new System.Windows.Forms.Label();
            this.txtOwnerFirst = new System.Windows.Forms.TextBox();
            this.lblOwnerFirst = new System.Windows.Forms.Label();
            this.lblSecOwner = new System.Windows.Forms.Label();
            this.cboBilling = new System.Windows.Forms.ComboBox();
            this.lblBilling = new System.Windows.Forms.Label();
            this.cboPlan = new System.Windows.Forms.ComboBox();
            this.lblPlan = new System.Windows.Forms.Label();
            this.lblSecSubscription = new System.Windows.Forms.Label();
            this.addressInput = new AutoResync.Controls.Shared.AddressInputControl();
            this.lblAddress = new System.Windows.Forms.Label();
            this.phoneContact = new AutoResync.Controls.Shared.PhoneInputControl();
            this.lblContact = new System.Windows.Forms.Label();
            this.txtBusinessEmail = new System.Windows.Forms.TextBox();
            this.lblBusinessEmail = new System.Windows.Forms.Label();
            this.txtCompanyName = new System.Windows.Forms.TextBox();
            this.lblCompanyName = new System.Windows.Forms.Label();
            this.lblSecCompany = new System.Windows.Forms.Label();
            this.pnlFooter = new System.Windows.Forms.Panel();
            this.btnProvision = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.lblError = new System.Windows.Forms.Label();
            this.pnlScroll.SuspendLayout();
            this.pnlFooter.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlScroll
            //
            this.pnlScroll.AutoScroll = true;
            this.pnlScroll.BackColor = System.Drawing.Color.White;
            this.pnlScroll.Controls.Add(this.txtOwnerPassword);
            this.pnlScroll.Controls.Add(this.lblOwnerPassword);
            this.pnlScroll.Controls.Add(this.txtOwnerEmail);
            this.pnlScroll.Controls.Add(this.lblOwnerEmail);
            this.pnlScroll.Controls.Add(this.txtOwnerLast);
            this.pnlScroll.Controls.Add(this.lblOwnerLast);
            this.pnlScroll.Controls.Add(this.txtOwnerFirst);
            this.pnlScroll.Controls.Add(this.lblOwnerFirst);
            this.pnlScroll.Controls.Add(this.lblSecOwner);
            this.pnlScroll.Controls.Add(this.cboBilling);
            this.pnlScroll.Controls.Add(this.lblBilling);
            this.pnlScroll.Controls.Add(this.cboPlan);
            this.pnlScroll.Controls.Add(this.lblPlan);
            this.pnlScroll.Controls.Add(this.lblSecSubscription);
            this.pnlScroll.Controls.Add(this.addressInput);
            this.pnlScroll.Controls.Add(this.lblAddress);
            this.pnlScroll.Controls.Add(this.phoneContact);
            this.pnlScroll.Controls.Add(this.lblContact);
            this.pnlScroll.Controls.Add(this.txtBusinessEmail);
            this.pnlScroll.Controls.Add(this.lblBusinessEmail);
            this.pnlScroll.Controls.Add(this.txtCompanyName);
            this.pnlScroll.Controls.Add(this.lblCompanyName);
            this.pnlScroll.Controls.Add(this.lblSecCompany);
            this.pnlScroll.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlScroll.Location = new System.Drawing.Point(0, 0);
            this.pnlScroll.Name = "pnlScroll";
            this.pnlScroll.Padding = new System.Windows.Forms.Padding(24, 16, 24, 16);
            this.pnlScroll.Size = new System.Drawing.Size(524, 540);
            this.pnlScroll.TabIndex = 0;
            //
            // lblSecCompany
            //
            this.lblSecCompany.AutoSize = true;
            this.lblSecCompany.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblSecCompany.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblSecCompany.Location = new System.Drawing.Point(24, 14);
            this.lblSecCompany.Name = "lblSecCompany";
            this.lblSecCompany.Size = new System.Drawing.Size(118, 19);
            this.lblSecCompany.TabIndex = 0;
            this.lblSecCompany.Text = "Company Details";
            //
            // lblCompanyName
            //
            this.lblCompanyName.AutoSize = true;
            this.lblCompanyName.Location = new System.Drawing.Point(24, 42);
            this.lblCompanyName.Name = "lblCompanyName";
            this.lblCompanyName.Size = new System.Drawing.Size(108, 17);
            this.lblCompanyName.TabIndex = 1;
            this.lblCompanyName.Text = "Company Name *";
            //
            // txtCompanyName
            //
            this.txtCompanyName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtCompanyName.Location = new System.Drawing.Point(24, 62);
            this.txtCompanyName.Name = "txtCompanyName";
            this.txtCompanyName.Size = new System.Drawing.Size(450, 24);
            this.txtCompanyName.TabIndex = 2;
            //
            // lblBusinessEmail
            //
            this.lblBusinessEmail.AutoSize = true;
            this.lblBusinessEmail.Location = new System.Drawing.Point(24, 96);
            this.lblBusinessEmail.Name = "lblBusinessEmail";
            this.lblBusinessEmail.Size = new System.Drawing.Size(102, 17);
            this.lblBusinessEmail.TabIndex = 3;
            this.lblBusinessEmail.Text = "Business Email *";
            //
            // txtBusinessEmail
            //
            this.txtBusinessEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtBusinessEmail.Location = new System.Drawing.Point(24, 116);
            this.txtBusinessEmail.Name = "txtBusinessEmail";
            this.txtBusinessEmail.Size = new System.Drawing.Size(450, 24);
            this.txtBusinessEmail.TabIndex = 4;
            //
            // lblContact
            //
            this.lblContact.AutoSize = true;
            this.lblContact.Location = new System.Drawing.Point(24, 150);
            this.lblContact.Name = "lblContact";
            this.lblContact.Size = new System.Drawing.Size(112, 17);
            this.lblContact.TabIndex = 5;
            this.lblContact.Text = "Contact Number *";
            //
            // phoneContact
            //
            this.phoneContact.BackColor = System.Drawing.Color.Transparent;
            this.phoneContact.Location = new System.Drawing.Point(24, 170);
            this.phoneContact.Name = "phoneContact";
            this.phoneContact.Size = new System.Drawing.Size(450, 28);
            this.phoneContact.TabIndex = 6;
            //
            // lblAddress
            //
            this.lblAddress.AutoSize = true;
            this.lblAddress.Location = new System.Drawing.Point(24, 208);
            this.lblAddress.Name = "lblAddress";
            this.lblAddress.Size = new System.Drawing.Size(64, 17);
            this.lblAddress.TabIndex = 7;
            this.lblAddress.Text = "Address *";
            //
            // addressInput
            //
            this.addressInput.BackColor = System.Drawing.Color.Transparent;
            this.addressInput.Location = new System.Drawing.Point(24, 228);
            this.addressInput.Name = "addressInput";
            this.addressInput.Size = new System.Drawing.Size(450, 96);
            this.addressInput.TabIndex = 8;
            //
            // lblSecSubscription
            //
            this.lblSecSubscription.AutoSize = true;
            this.lblSecSubscription.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblSecSubscription.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblSecSubscription.Location = new System.Drawing.Point(24, 338);
            this.lblSecSubscription.Name = "lblSecSubscription";
            this.lblSecSubscription.Size = new System.Drawing.Size(92, 19);
            this.lblSecSubscription.TabIndex = 9;
            this.lblSecSubscription.Text = "Subscription";
            //
            // lblPlan
            //
            this.lblPlan.AutoSize = true;
            this.lblPlan.Location = new System.Drawing.Point(24, 366);
            this.lblPlan.Name = "lblPlan";
            this.lblPlan.Size = new System.Drawing.Size(118, 17);
            this.lblPlan.TabIndex = 10;
            this.lblPlan.Text = "Subscription Plan *";
            //
            // cboPlan
            //
            this.cboPlan.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPlan.FormattingEnabled = true;
            this.cboPlan.Items.AddRange(new object[] {
                "1 - Starter",
                "2 - Professional",
                "3 - Enterprise"});
            this.cboPlan.Location = new System.Drawing.Point(24, 386);
            this.cboPlan.Name = "cboPlan";
            this.cboPlan.Size = new System.Drawing.Size(450, 24);
            this.cboPlan.TabIndex = 11;
            //
            // lblBilling
            //
            this.lblBilling.AutoSize = true;
            this.lblBilling.Location = new System.Drawing.Point(24, 420);
            this.lblBilling.Name = "lblBilling";
            this.lblBilling.Size = new System.Drawing.Size(96, 17);
            this.lblBilling.TabIndex = 12;
            this.lblBilling.Text = "Billing Period *";
            //
            // cboBilling
            //
            this.cboBilling.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBilling.FormattingEnabled = true;
            this.cboBilling.Items.AddRange(new object[] {
                "1 - Monthly",
                "2 - Quarterly",
                "3 - Yearly"});
            this.cboBilling.Location = new System.Drawing.Point(24, 440);
            this.cboBilling.Name = "cboBilling";
            this.cboBilling.Size = new System.Drawing.Size(450, 24);
            this.cboBilling.TabIndex = 13;
            //
            // lblSecOwner
            //
            this.lblSecOwner.AutoSize = true;
            this.lblSecOwner.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblSecOwner.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblSecOwner.Location = new System.Drawing.Point(24, 480);
            this.lblSecOwner.Name = "lblSecOwner";
            this.lblSecOwner.Size = new System.Drawing.Size(148, 19);
            this.lblSecOwner.TabIndex = 14;
            this.lblSecOwner.Text = "Initial Owner Account";
            //
            // lblOwnerFirst
            //
            this.lblOwnerFirst.AutoSize = true;
            this.lblOwnerFirst.Location = new System.Drawing.Point(24, 508);
            this.lblOwnerFirst.Name = "lblOwnerFirst";
            this.lblOwnerFirst.Size = new System.Drawing.Size(118, 17);
            this.lblOwnerFirst.TabIndex = 15;
            this.lblOwnerFirst.Text = "Owner First Name *";
            //
            // txtOwnerFirst
            //
            this.txtOwnerFirst.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtOwnerFirst.Location = new System.Drawing.Point(24, 528);
            this.txtOwnerFirst.Name = "txtOwnerFirst";
            this.txtOwnerFirst.Size = new System.Drawing.Size(450, 24);
            this.txtOwnerFirst.TabIndex = 16;
            //
            // lblOwnerLast
            //
            this.lblOwnerLast.AutoSize = true;
            this.lblOwnerLast.Location = new System.Drawing.Point(24, 562);
            this.lblOwnerLast.Name = "lblOwnerLast";
            this.lblOwnerLast.Size = new System.Drawing.Size(116, 17);
            this.lblOwnerLast.TabIndex = 17;
            this.lblOwnerLast.Text = "Owner Last Name *";
            //
            // txtOwnerLast
            //
            this.txtOwnerLast.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtOwnerLast.Location = new System.Drawing.Point(24, 582);
            this.txtOwnerLast.Name = "txtOwnerLast";
            this.txtOwnerLast.Size = new System.Drawing.Size(450, 24);
            this.txtOwnerLast.TabIndex = 18;
            //
            // lblOwnerEmail
            //
            this.lblOwnerEmail.AutoSize = true;
            this.lblOwnerEmail.Location = new System.Drawing.Point(24, 616);
            this.lblOwnerEmail.Name = "lblOwnerEmail";
            this.lblOwnerEmail.Size = new System.Drawing.Size(230, 17);
            this.lblOwnerEmail.TabIndex = 19;
            this.lblOwnerEmail.Text = "Owner Login Email * (Globally Unique)";
            //
            // txtOwnerEmail
            //
            this.txtOwnerEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtOwnerEmail.Location = new System.Drawing.Point(24, 636);
            this.txtOwnerEmail.Name = "txtOwnerEmail";
            this.txtOwnerEmail.Size = new System.Drawing.Size(450, 24);
            this.txtOwnerEmail.TabIndex = 20;
            //
            // lblOwnerPassword
            //
            this.lblOwnerPassword.AutoSize = true;
            this.lblOwnerPassword.Location = new System.Drawing.Point(24, 670);
            this.lblOwnerPassword.Name = "lblOwnerPassword";
            this.lblOwnerPassword.Size = new System.Drawing.Size(192, 17);
            this.lblOwnerPassword.TabIndex = 21;
            this.lblOwnerPassword.Text = "Owner Password * (min 8 chars)";
            //
            // txtOwnerPassword
            //
            this.txtOwnerPassword.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtOwnerPassword.Location = new System.Drawing.Point(24, 690);
            this.txtOwnerPassword.Name = "txtOwnerPassword";
            this.txtOwnerPassword.Size = new System.Drawing.Size(450, 24);
            this.txtOwnerPassword.TabIndex = 22;
            this.txtOwnerPassword.UseSystemPasswordChar = true;
            //
            // pnlFooter
            //
            this.pnlFooter.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.pnlFooter.Controls.Add(this.btnProvision);
            this.pnlFooter.Controls.Add(this.btnCancel);
            this.pnlFooter.Controls.Add(this.lblError);
            this.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlFooter.Location = new System.Drawing.Point(0, 540);
            this.pnlFooter.Name = "pnlFooter";
            this.pnlFooter.Size = new System.Drawing.Size(524, 82);
            this.pnlFooter.TabIndex = 1;
            //
            // lblError
            //
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.lblError.Location = new System.Drawing.Point(24, 8);
            this.lblError.Name = "lblError";
            this.lblError.Size = new System.Drawing.Size(476, 22);
            this.lblError.TabIndex = 0;
            //
            // btnCancel
            //
            this.btnCancel.BackColor = System.Drawing.Color.White;
            this.btnCancel.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCancel.Location = new System.Drawing.Point(280, 36);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(100, 34);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            //
            // btnProvision
            //
            this.btnProvision.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnProvision.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnProvision.FlatAppearance.BorderSize = 0;
            this.btnProvision.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnProvision.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnProvision.ForeColor = System.Drawing.Color.White;
            this.btnProvision.Location = new System.Drawing.Point(388, 36);
            this.btnProvision.Name = "btnProvision";
            this.btnProvision.Size = new System.Drawing.Size(112, 34);
            this.btnProvision.TabIndex = 2;
            this.btnProvision.Text = "Provision";
            this.btnProvision.UseVisualStyleBackColor = false;
            this.btnProvision.Click += new System.EventHandler(this.btnProvision_Click);
            //
            // RegisterTenantForm
            //
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(524, 622);
            this.Controls.Add(this.pnlScroll);
            this.Controls.Add(this.pnlFooter);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "RegisterTenantForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Register & Provision Company";
            this.pnlScroll.ResumeLayout(false);
            this.pnlScroll.PerformLayout();
            this.pnlFooter.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
