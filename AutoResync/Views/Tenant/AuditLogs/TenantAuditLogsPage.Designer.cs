namespace AutoResync.Views.Tenant.AuditLogs
{
    partial class TenantAuditLogsPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Panel pnlToolbar;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvLogs;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colActor;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAction;
        private System.Windows.Forms.DataGridViewTextBoxColumn colEntity;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetails;
        private System.Windows.Forms.Panel pnlPagination;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.FlowLayoutPanel flpPager;
        private System.Windows.Forms.Button btnPrev;
        private System.Windows.Forms.Label lblPageInfo;
        private System.Windows.Forms.Button btnNext;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblError = new System.Windows.Forms.Label();
            this.pnlToolbar = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvLogs = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colActor = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAction = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEntity = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetails = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.lblCount = new System.Windows.Forms.Label();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLogs)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.SuspendLayout();

            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Size = new System.Drawing.Size(952, 60);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Text = "Audit Logs";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Text = "Track system activity, repair status updates, payments, and account actions across your branches.";

            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.lblError.Size = new System.Drawing.Size(952, 34);
            this.lblError.Visible = false;

            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Height = 52;
            this.pnlToolbar.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.pnlToolbar.Controls.Add(this.btnRefresh);
            this.pnlToolbar.Controls.Add(this.btnSearch);
            this.pnlToolbar.Controls.Add(this.txtSearch);

            this.txtSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtSearch.Location = new System.Drawing.Point(12, 12);
            this.txtSearch.Size = new System.Drawing.Size(280, 26);
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);

            this.btnSearch.Location = new System.Drawing.Point(300, 10);
            this.btnSearch.Size = new System.Drawing.Size(80, 30);
            this.btnSearch.Text = "Search";
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);

            this.btnRefresh.Location = new System.Drawing.Point(388, 10);
            this.btnRefresh.Size = new System.Drawing.Size(86, 30);
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            this.dgvLogs.AllowUserToAddRows = false;
            this.dgvLogs.AllowUserToDeleteRows = false;
            this.dgvLogs.AutoGenerateColumns = false;
            this.dgvLogs.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvLogs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvLogs.MultiSelect = false;
            this.dgvLogs.ReadOnly = true;
            this.dgvLogs.RowHeadersVisible = false;
            this.dgvLogs.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLogs.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colDate, this.colActor, this.colAction, this.colEntity, this.colDetails
            });
            this.dgvLogs.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvLogs_CellFormatting);

            this.colDate.DataPropertyName = "OccurredAt"; this.colDate.FillWeight = 110F; this.colDate.HeaderText = "Date"; this.colDate.Name = "colDate"; this.colDate.ReadOnly = true;
            this.colActor.DataPropertyName = "ActorEmail"; this.colActor.FillWeight = 135F; this.colActor.HeaderText = "Actor"; this.colActor.Name = "colActor"; this.colActor.ReadOnly = true;
            this.colAction.DataPropertyName = "Action"; this.colAction.FillWeight = 115F; this.colAction.HeaderText = "Action"; this.colAction.Name = "colAction"; this.colAction.ReadOnly = true;
            this.colEntity.DataPropertyName = "EntityName"; this.colEntity.FillWeight = 90F; this.colEntity.HeaderText = "Module"; this.colEntity.Name = "colEntity"; this.colEntity.ReadOnly = true;
            this.colDetails.DataPropertyName = "Details"; this.colDetails.FillWeight = 230F; this.colDetails.HeaderText = "Details"; this.colDetails.Name = "colDetails"; this.colDetails.ReadOnly = true;

            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Height = 46;
            this.pnlPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlPagination.Controls.Add(this.flpPager);
            this.pnlPagination.Controls.Add(this.lblCount);

            this.lblCount.Dock = System.Windows.Forms.DockStyle.Left;
            this.lblCount.Width = 240;
            this.lblCount.Text = "Showing 0 of 0";
            this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.flpPager.AutoSize = true;
            this.flpPager.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpPager.WrapContents = false;
            this.flpPager.Controls.Add(this.btnPrev);
            this.flpPager.Controls.Add(this.lblPageInfo);
            this.flpPager.Controls.Add(this.btnNext);

            this.btnPrev.Size = new System.Drawing.Size(80, 30);
            this.btnPrev.Text = "Previous";
            this.btnPrev.Enabled = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);

            this.lblPageInfo.AutoSize = true;
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(8, 6, 8, 0);
            this.lblPageInfo.Text = "Page 1 of 1";

            this.btnNext.Size = new System.Drawing.Size(74, 30);
            this.btnNext.Text = "Next";
            this.btnNext.Enabled = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);

            this.Controls.Add(this.dgvLogs);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Controls.Add(this.pnlPagination);
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Name = "TenantAuditLogsPage";
            this.Size = new System.Drawing.Size(1000, 656);

            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLogs)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.pnlPagination.PerformLayout();
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
