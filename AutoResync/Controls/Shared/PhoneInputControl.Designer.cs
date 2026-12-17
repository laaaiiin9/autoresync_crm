namespace AutoResync.Controls.Shared
{
    partial class PhoneInputControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblCountryPrefix;
        private System.Windows.Forms.TextBox txtNumber;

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
            this.lblCountryPrefix = new System.Windows.Forms.Label();
            this.txtNumber = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            //
            // lblCountryPrefix
            //
            this.lblCountryPrefix.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
            this.lblCountryPrefix.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lblCountryPrefix.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCountryPrefix.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblCountryPrefix.Location = new System.Drawing.Point(0, 0);
            this.lblCountryPrefix.Name = "lblCountryPrefix";
            this.lblCountryPrefix.Size = new System.Drawing.Size(78, 24);
            this.lblCountryPrefix.TabIndex = 0;
            this.lblCountryPrefix.Text = "PH +63";
            this.lblCountryPrefix.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // txtNumber
            //
            this.txtNumber.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtNumber.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtNumber.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.txtNumber.Location = new System.Drawing.Point(82, 0);
            this.txtNumber.MaxLength = 15;
            this.txtNumber.Name = "txtNumber";
            this.txtNumber.Size = new System.Drawing.Size(358, 24);
            this.txtNumber.TabIndex = 1;
            this.txtNumber.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.txtNumber_KeyPress);
            //
            // PhoneInputControl
            //
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this.txtNumber);
            this.Controls.Add(this.lblCountryPrefix);
            this.Name = "PhoneInputControl";
            this.Size = new System.Drawing.Size(440, 28);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
