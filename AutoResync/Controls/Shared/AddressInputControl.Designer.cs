namespace AutoResync.Controls.Shared
{
    partial class AddressInputControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblStreet;
        private System.Windows.Forms.TextBox txtStreet;
        private System.Windows.Forms.Label lblRegion;
        private System.Windows.Forms.ComboBox cboRegion;
        private System.Windows.Forms.Label lblCity;
        private System.Windows.Forms.ComboBox cboCity;
        private System.Windows.Forms.Label lblPostal;
        private System.Windows.Forms.TextBox txtPostal;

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
            this.lblStreet = new System.Windows.Forms.Label();
            this.txtStreet = new System.Windows.Forms.TextBox();
            this.lblRegion = new System.Windows.Forms.Label();
            this.cboRegion = new System.Windows.Forms.ComboBox();
            this.lblCity = new System.Windows.Forms.Label();
            this.cboCity = new System.Windows.Forms.ComboBox();
            this.lblPostal = new System.Windows.Forms.Label();
            this.txtPostal = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            //
            // lblStreet
            //
            this.lblStreet.AutoSize = true;
            this.lblStreet.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblStreet.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblStreet.Location = new System.Drawing.Point(0, 0);
            this.lblStreet.Name = "lblStreet";
            this.lblStreet.Size = new System.Drawing.Size(128, 13);
            this.lblStreet.TabIndex = 0;
            this.lblStreet.Text = "Street Address / Building";
            //
            // txtStreet
            //
            this.txtStreet.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtStreet.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtStreet.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.txtStreet.Location = new System.Drawing.Point(0, 16);
            this.txtStreet.Name = "txtStreet";
            this.txtStreet.Size = new System.Drawing.Size(440, 24);
            this.txtStreet.TabIndex = 1;
            //
            // lblRegion
            //
            this.lblRegion.AutoSize = true;
            this.lblRegion.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblRegion.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblRegion.Location = new System.Drawing.Point(0, 48);
            this.lblRegion.Name = "lblRegion";
            this.lblRegion.Size = new System.Drawing.Size(96, 13);
            this.lblRegion.TabIndex = 2;
            this.lblRegion.Text = "Province / Region";
            //
            // cboRegion
            //
            this.cboRegion.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboRegion.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboRegion.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRegion.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.cboRegion.Location = new System.Drawing.Point(0, 64);
            this.cboRegion.Name = "cboRegion";
            this.cboRegion.Size = new System.Drawing.Size(166, 24);
            this.cboRegion.TabIndex = 3;
            this.cboRegion.SelectedIndexChanged += new System.EventHandler(this.cboRegion_SelectedIndexChanged);
            //
            // lblCity
            //
            this.lblCity.AutoSize = true;
            this.lblCity.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblCity.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblCity.Location = new System.Drawing.Point(174, 48);
            this.lblCity.Name = "lblCity";
            this.lblCity.Size = new System.Drawing.Size(99, 13);
            this.lblCity.TabIndex = 4;
            this.lblCity.Text = "City / Municipality";
            //
            // cboCity
            //
            this.cboCity.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboCity.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboCity.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCity.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.cboCity.Location = new System.Drawing.Point(174, 64);
            this.cboCity.Name = "cboCity";
            this.cboCity.Size = new System.Drawing.Size(166, 24);
            this.cboCity.TabIndex = 5;
            //
            // lblPostal
            //
            this.lblPostal.AutoSize = true;
            this.lblPostal.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblPostal.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblPostal.Location = new System.Drawing.Point(348, 48);
            this.lblPostal.Name = "lblPostal";
            this.lblPostal.Size = new System.Drawing.Size(66, 13);
            this.lblPostal.TabIndex = 6;
            this.lblPostal.Text = "Postal Code";
            //
            // txtPostal
            //
            this.txtPostal.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtPostal.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtPostal.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.txtPostal.Location = new System.Drawing.Point(348, 64);
            this.txtPostal.MaxLength = 10;
            this.txtPostal.Name = "txtPostal";
            this.txtPostal.Size = new System.Drawing.Size(92, 24);
            this.txtPostal.TabIndex = 7;
            //
            // AddressInputControl
            //
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this.txtPostal);
            this.Controls.Add(this.lblPostal);
            this.Controls.Add(this.cboCity);
            this.Controls.Add(this.lblCity);
            this.Controls.Add(this.cboRegion);
            this.Controls.Add(this.lblRegion);
            this.Controls.Add(this.txtStreet);
            this.Controls.Add(this.lblStreet);
            this.Name = "AddressInputControl";
            this.Size = new System.Drawing.Size(440, 96);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
