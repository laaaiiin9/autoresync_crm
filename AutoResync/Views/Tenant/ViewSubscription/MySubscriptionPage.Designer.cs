namespace AutoResync.Views.Tenant.Subscription
{
    partial class MySubscriptionPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Panel pnlScrollHost;
        private System.Windows.Forms.FlowLayoutPanel flpCards;
        private System.Windows.Forms.Panel pnlFeaturesCard;
        private System.Windows.Forms.Label lblFeaturesTitle;
        private System.Windows.Forms.FlowLayoutPanel flpFeatures;
        private System.Windows.Forms.Panel pnlPaymentsCard;
        private System.Windows.Forms.Label lblPaymentsTitle;
        private System.Windows.Forms.DataGridView dgvPayments;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRef;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAmount;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMethod;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPaidAt;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.pnlScrollHost = new System.Windows.Forms.Panel();
            this.flpCards = new System.Windows.Forms.FlowLayoutPanel();
            this.pnlFeaturesCard = new System.Windows.Forms.Panel();
            this.lblFeaturesTitle = new System.Windows.Forms.Label();
            this.flpFeatures = new System.Windows.Forms.FlowLayoutPanel();
            this.pnlPaymentsCard = new System.Windows.Forms.Panel();
            this.lblPaymentsTitle = new System.Windows.Forms.Label();
            this.dgvPayments = new System.Windows.Forms.DataGridView();
            this.colRef = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAmount = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMethod = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPaidAt = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlHeader.SuspendLayout();
            this.pnlScrollHost.SuspendLayout();
            this.pnlFeaturesCard.SuspendLayout();
            this.pnlPaymentsCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPayments)).BeginInit();
            this.SuspendLayout();

            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Size = new System.Drawing.Size(952, 60);
            this.pnlHeader.Controls.Add(this.btnRefresh);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Text = "My Subscription";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Text = "View your active subscription status, plan limits, included features, and billing history.";

            this.btnRefresh.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRefresh.Location = new System.Drawing.Point(862, 12);
            this.btnRefresh.Size = new System.Drawing.Size(90, 32);
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            this.pnlScrollHost.AutoScroll = true;
            this.pnlScrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlScrollHost.Padding = new System.Windows.Forms.Padding(0, 10, 0, 16);
            this.pnlScrollHost.Controls.Add(this.pnlPaymentsCard);
            this.pnlScrollHost.Controls.Add(this.pnlFeaturesCard);
            this.pnlScrollHost.Controls.Add(this.flpCards);

            this.flpCards.AutoSize = true;
            this.flpCards.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpCards.MinimumSize = new System.Drawing.Size(0, 120);
            this.flpCards.Padding = new System.Windows.Forms.Padding(0, 0, 0, 12);

            this.pnlFeaturesCard.BackColor = System.Drawing.Color.White;
            this.pnlFeaturesCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlFeaturesCard.Padding = new System.Windows.Forms.Padding(18, 14, 18, 16);
            this.pnlFeaturesCard.Size = new System.Drawing.Size(952, 180);
            this.pnlFeaturesCard.Controls.Add(this.flpFeatures);
            this.pnlFeaturesCard.Controls.Add(this.lblFeaturesTitle);

            this.lblFeaturesTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblFeaturesTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            this.lblFeaturesTitle.Height = 28;
            this.lblFeaturesTitle.Text = "Included Plan Features";

            this.flpFeatures.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFeatures.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flpFeatures.WrapContents = true;
            this.flpFeatures.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);

            this.pnlPaymentsCard.BackColor = System.Drawing.Color.White;
            this.pnlPaymentsCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlPaymentsCard.Padding = new System.Windows.Forms.Padding(18, 16, 18, 16);
            this.pnlPaymentsCard.Size = new System.Drawing.Size(952, 280);
            this.pnlPaymentsCard.Controls.Add(this.dgvPayments);
            this.pnlPaymentsCard.Controls.Add(this.lblPaymentsTitle);

            this.lblPaymentsTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPaymentsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
            this.lblPaymentsTitle.Height = 30;
            this.lblPaymentsTitle.Text = "Subscription Payment History";

            this.dgvPayments.AllowUserToAddRows = false;
            this.dgvPayments.AllowUserToDeleteRows = false;
            this.dgvPayments.AutoGenerateColumns = false;
            this.dgvPayments.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvPayments.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPayments.MultiSelect = false;
            this.dgvPayments.ReadOnly = true;
            this.dgvPayments.RowHeadersVisible = false;
            this.dgvPayments.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPayments.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colRef, this.colAmount, this.colMethod, this.colStatus, this.colPaidAt
            });
            this.dgvPayments.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvPayments_CellFormatting);

            this.colRef.DataPropertyName = "ReferenceNumber"; this.colRef.FillWeight = 130F; this.colRef.HeaderText = "Reference"; this.colRef.ReadOnly = true;
            this.colAmount.DataPropertyName = "Amount"; this.colAmount.FillWeight = 90F; this.colAmount.HeaderText = "Amount"; this.colAmount.ReadOnly = true;
            this.colMethod.DataPropertyName = "PaymentMethod"; this.colMethod.FillWeight = 90F; this.colMethod.HeaderText = "Method"; this.colMethod.ReadOnly = true;
            this.colStatus.DataPropertyName = "Status"; this.colStatus.FillWeight = 85F; this.colStatus.HeaderText = "Status"; this.colStatus.ReadOnly = true;
            this.colPaidAt.DataPropertyName = "PaidAt"; this.colPaidAt.FillWeight = 120F; this.colPaidAt.HeaderText = "Date Paid"; this.colPaidAt.ReadOnly = true;

            this.Controls.Add(this.pnlScrollHost);
            this.Controls.Add(this.pnlHeader);
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Name = "MySubscriptionPage";
            this.Size = new System.Drawing.Size(1000, 656);

            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlScrollHost.ResumeLayout(false);
            this.pnlScrollHost.PerformLayout();
            this.pnlFeaturesCard.ResumeLayout(false);
            this.pnlPaymentsCard.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPayments)).EndInit();
            this.ResumeLayout(false);
        }
    }
}
