namespace AutoResync.Views.Platform.Tenants
{
    partial class EditTenantForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblCompanyName;
        private System.Windows.Forms.TextBox txtCompanyName;
        private System.Windows.Forms.Label lblBusinessEmail;
        private System.Windows.Forms.TextBox txtBusinessEmail;
        private System.Windows.Forms.Label lblContact;
        private AutoResync.Controls.Shared.PhoneInputControl phoneContact;
        private System.Windows.Forms.Label lblAddress;
        private AutoResync.Controls.Shared.AddressInputControl addressInput;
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
            this.lblCompanyName = new System.Windows.Forms.Label();
            this.txtCompanyName = new System.Windows.Forms.TextBox();
            this.lblBusinessEmail = new System.Windows.Forms.Label();
            this.txtBusinessEmail = new System.Windows.Forms.TextBox();
            this.lblContact = new System.Windows.Forms.Label();
            this.phoneContact = new AutoResync.Controls.Shared.PhoneInputControl();
            this.lblAddress = new System.Windows.Forms.Label();
            this.addressInput = new AutoResync.Controls.Shared.AddressInputControl();
            this.lblError = new System.Windows.Forms.Label();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // lblCompanyName
            //
            this.lblCompanyName.AutoSize = true;
            this.lblCompanyName.Location = new System.Drawing.Point(24, 20);
            this.lblCompanyName.Name = "lblCompanyName";
            this.lblCompanyName.Size = new System.Drawing.Size(108, 17);
            this.lblCompanyName.TabIndex = 0;
            this.lblCompanyName.Text = "Company Name *";
            //
            // txtCompanyName
            //
            this.txtCompanyName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtCompanyName.Location = new System.Drawing.Point(24, 40);
            this.txtCompanyName.Name = "txtCompanyName";
            this.txtCompanyName.Size = new System.Drawing.Size(444, 24);
            this.txtCompanyName.TabIndex = 1;
            //
            // lblBusinessEmail
            //
            this.lblBusinessEmail.AutoSize = true;
            this.lblBusinessEmail.Location = new System.Drawing.Point(24, 76);
            this.lblBusinessEmail.Name = "lblBusinessEmail";
            this.lblBusinessEmail.Size = new System.Drawing.Size(102, 17);
            this.lblBusinessEmail.TabIndex = 2;
            this.lblBusinessEmail.Text = "Business Email *";
            //
            // txtBusinessEmail
            //
            this.txtBusinessEmail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtBusinessEmail.Location = new System.Drawing.Point(24, 96);
            this.txtBusinessEmail.Name = "txtBusinessEmail";
            this.txtBusinessEmail.Size = new System.Drawing.Size(444, 24);
            this.txtBusinessEmail.TabIndex = 3;
            //
            // lblContact
            //
            this.lblContact.AutoSize = true;
            this.lblContact.Location = new System.Drawing.Point(24, 132);
            this.lblContact.Name = "lblContact";
            this.lblContact.Size = new System.Drawing.Size(112, 17);
            this.lblContact.TabIndex = 4;
            this.lblContact.Text = "Contact Number *";
            //
            // phoneContact
            //
            this.phoneContact.BackColor = System.Drawing.Color.Transparent;
            this.phoneContact.Location = new System.Drawing.Point(24, 152);
            this.phoneContact.Name = "phoneContact";
            this.phoneContact.Size = new System.Drawing.Size(444, 28);
            this.phoneContact.TabIndex = 5;
            //
            // lblAddress
            //
            this.lblAddress.AutoSize = true;
            this.lblAddress.Location = new System.Drawing.Point(24, 192);
            this.lblAddress.Name = "lblAddress";
            this.lblAddress.Size = new System.Drawing.Size(64, 17);
            this.lblAddress.TabIndex = 6;
            this.lblAddress.Text = "Address *";
            //
            // addressInput
            //
            this.addressInput.BackColor = System.Drawing.Color.Transparent;
            this.addressInput.Location = new System.Drawing.Point(24, 212);
            this.addressInput.Name = "addressInput";
            this.addressInput.Size = new System.Drawing.Size(444, 96);
            this.addressInput.TabIndex = 7;
            //
            // lblError
            //
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.lblError.Location = new System.Drawing.Point(24, 322);
            this.lblError.Name = "lblError";
            this.lblError.Size = new System.Drawing.Size(444, 30);
            this.lblError.TabIndex = 8;
            //
            // btnCancel
            //
            this.btnCancel.BackColor = System.Drawing.Color.White;
            this.btnCancel.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCancel.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCancel.Location = new System.Drawing.Point(240, 362);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(100, 34);
            this.btnCancel.TabIndex = 9;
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
            this.btnSave.Location = new System.Drawing.Point(348, 362);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(120, 34);
            this.btnSave.TabIndex = 10;
            this.btnSave.Text = "Save Changes";
            this.btnSave.UseVisualStyleBackColor = false;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            //
            // EditTenantForm
            //
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(492, 418);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.addressInput);
            this.Controls.Add(this.lblAddress);
            this.Controls.Add(this.phoneContact);
            this.Controls.Add(this.lblContact);
            this.Controls.Add(this.txtBusinessEmail);
            this.Controls.Add(this.lblBusinessEmail);
            this.Controls.Add(this.txtCompanyName);
            this.Controls.Add(this.lblCompanyName);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "EditTenantForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Edit Company";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
