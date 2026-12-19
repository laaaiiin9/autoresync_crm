namespace AutoResync.Views.Platform.Subscriptions
{
    partial class SubscriptionsPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.Panel pnlToolbar;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.ComboBox cboRecordScope;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnChangePlan;
        private System.Windows.Forms.Button btnPay;
        private System.Windows.Forms.Button btnSuspend;
        private System.Windows.Forms.Button btnReactivate;
        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvItems;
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
            this.cboRecordScope = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnChangePlan = new System.Windows.Forms.Button();
            this.btnPay = new System.Windows.Forms.Button();
            this.btnSuspend = new System.Windows.Forms.Button();
            this.btnReactivate = new System.Windows.Forms.Button();
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.btnRestore = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvItems = new System.Windows.Forms.DataGridView();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.SuspendLayout();
            // pnlHeader
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(952, 56);
            this.pnlHeader.TabIndex = 0;
            // lblTitle
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(150, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Subscriptions";
            // lblSubtitle
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(520, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Manage company subscriptions, plan & billing changes, renewals, and subscription payments.";
            // lblError
            this.lblError.BackColor = System.Drawing.Color.FromArgb(254, 242, 242);
            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.lblError.Location = new System.Drawing.Point(24, 74);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.lblError.Size = new System.Drawing.Size(952, 34);
            this.lblError.TabIndex = 1;
            this.lblError.Visible = false;
            // pnlToolbar
            this.pnlToolbar.BackColor = System.Drawing.Color.White;
            this.pnlToolbar.Controls.Add(this.cboRecordScope);
            this.pnlToolbar.Controls.Add(this.btnSearch);
            this.pnlToolbar.Controls.Add(this.txtSearch);
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Location = new System.Drawing.Point(24, 108);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.pnlToolbar.Size = new System.Drawing.Size(952, 52);
            this.pnlToolbar.TabIndex = 2;
            // txtSearch
            this.txtSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtSearch.Location = new System.Drawing.Point(12, 13);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(220, 24);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);
            // btnSearch
            this.btnSearch.BackColor = System.Drawing.Color.White;
            this.btnSearch.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSearch.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSearch.Location = new System.Drawing.Point(240, 11);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(76, 28);
            this.btnSearch.TabIndex = 1;
            this.btnSearch.Text = "Search";
            this.btnSearch.UseVisualStyleBackColor = false;
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // cboRecordScope
            this.cboRecordScope.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRecordScope.FormattingEnabled = true;
            this.cboRecordScope.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
            this.cboRecordScope.Location = new System.Drawing.Point(324, 13);
            this.cboRecordScope.Name = "cboRecordScope";
            this.cboRecordScope.Size = new System.Drawing.Size(124, 24);
            this.cboRecordScope.TabIndex = 2;
            this.cboRecordScope.SelectedIndexChanged += new System.EventHandler(this.cboRecordScope_SelectedIndexChanged);
            // flpActions
            this.flpActions.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpActions.Controls.Add(this.btnChangePlan);
            this.flpActions.Controls.Add(this.btnPay);
            this.flpActions.Controls.Add(this.btnSuspend);
            this.flpActions.Controls.Add(this.btnReactivate);
            this.flpActions.Controls.Add(this.btnDeactivate);
            this.flpActions.Controls.Add(this.btnRestore);
            this.flpActions.Controls.Add(this.btnRefresh);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpActions.Location = new System.Drawing.Point(24, 160);
            this.flpActions.Name = "flpActions";
            this.flpActions.Padding = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this.flpActions.Size = new System.Drawing.Size(952, 46);
            this.flpActions.TabIndex = 3;
            this.flpActions.WrapContents = false;
            // btnChangePlan
            this.btnChangePlan.BackColor = System.Drawing.Color.White;
            this.btnChangePlan.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnChangePlan.Enabled = false;
            this.btnChangePlan.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnChangePlan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnChangePlan.Location = new System.Drawing.Point(0, 8);
            this.btnChangePlan.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnChangePlan.Name = "btnChangePlan";
            this.btnChangePlan.Size = new System.Drawing.Size(148, 30);
            this.btnChangePlan.TabIndex = 0;
            this.btnChangePlan.Text = "Change Plan / Billing";
            this.btnChangePlan.UseVisualStyleBackColor = false;
            this.btnChangePlan.Click += new System.EventHandler(this.btnChangePlan_Click);
            // btnPay
            this.btnPay.BackColor = System.Drawing.Color.White;
            this.btnPay.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnPay.Enabled = false;
            this.btnPay.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnPay.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPay.Location = new System.Drawing.Point(156, 8);
            this.btnPay.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnPay.Name = "btnPay";
            this.btnPay.Size = new System.Drawing.Size(118, 30);
            this.btnPay.TabIndex = 1;
            this.btnPay.Text = "Record Payment";
            this.btnPay.UseVisualStyleBackColor = false;
            this.btnPay.Click += new System.EventHandler(this.btnPay_Click);
            // btnSuspend
            this.btnSuspend.BackColor = System.Drawing.Color.White;
            this.btnSuspend.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSuspend.Enabled = false;
            this.btnSuspend.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnSuspend.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSuspend.Location = new System.Drawing.Point(282, 8);
            this.btnSuspend.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnSuspend.Name = "btnSuspend";
            this.btnSuspend.Size = new System.Drawing.Size(82, 30);
            this.btnSuspend.TabIndex = 2;
            this.btnSuspend.Text = "Suspend";
            this.btnSuspend.UseVisualStyleBackColor = false;
            this.btnSuspend.Click += new System.EventHandler(this.btnSuspend_Click);
            // btnReactivate
            this.btnReactivate.BackColor = System.Drawing.Color.White;
            this.btnReactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReactivate.Enabled = false;
            this.btnReactivate.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnReactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReactivate.Location = new System.Drawing.Point(372, 8);
            this.btnReactivate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnReactivate.Name = "btnReactivate";
            this.btnReactivate.Size = new System.Drawing.Size(92, 30);
            this.btnReactivate.TabIndex = 3;
            this.btnReactivate.Text = "Reactivate";
            this.btnReactivate.UseVisualStyleBackColor = false;
            this.btnReactivate.Click += new System.EventHandler(this.btnReactivate_Click);
            // btnDeactivate
            this.btnDeactivate.BackColor = System.Drawing.Color.White;
            this.btnDeactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDeactivate.Enabled = false;
            this.btnDeactivate.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnDeactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeactivate.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnDeactivate.Location = new System.Drawing.Point(472, 8);
            this.btnDeactivate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Size = new System.Drawing.Size(96, 30);
            this.btnDeactivate.TabIndex = 4;
            this.btnDeactivate.Text = "Deactivate";
            this.btnDeactivate.UseVisualStyleBackColor = false;
            this.btnDeactivate.Click += new System.EventHandler(this.btnDeactivate_Click);
            // btnRestore
            this.btnRestore.BackColor = System.Drawing.Color.White;
            this.btnRestore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRestore.Enabled = false;
            this.btnRestore.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRestore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRestore.ForeColor = System.Drawing.Color.FromArgb(46, 158, 107);
            this.btnRestore.Location = new System.Drawing.Point(576, 8);
            this.btnRestore.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(84, 30);
            this.btnRestore.TabIndex = 5;
            this.btnRestore.Text = "Restore";
            this.btnRestore.UseVisualStyleBackColor = false;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);
            // btnRefresh
            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Location = new System.Drawing.Point(668, 8);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(82, 30);
            this.btnRefresh.TabIndex = 6;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // dgvItems
            this.dgvItems.AllowUserToAddRows = false;
            this.dgvItems.AllowUserToDeleteRows = false;
            this.dgvItems.AutoGenerateColumns = false;
            this.dgvItems.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvItems.BackgroundColor = System.Drawing.Color.White;
            this.dgvItems.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvItems.ColumnHeadersHeight = 36;
            this.dgvItems.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvItems.Location = new System.Drawing.Point(24, 206);
            this.dgvItems.MultiSelect = false;
            this.dgvItems.Name = "dgvItems";
            this.dgvItems.ReadOnly = true;
            this.dgvItems.RowHeadersVisible = false;
            this.dgvItems.RowTemplate.Height = 34;
            this.dgvItems.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvItems.Size = new System.Drawing.Size(952, 386);
            this.dgvItems.TabIndex = 4;
            this.dgvItems.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvItems_CellFormatting);
            this.dgvItems.SelectionChanged += new System.EventHandler(this.dgvItems_SelectionChanged);
            // pnlPagination
            this.pnlPagination.BackColor = System.Drawing.Color.White;
            this.pnlPagination.Controls.Add(this.flpPager);
            this.pnlPagination.Controls.Add(this.lblCount);
            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Location = new System.Drawing.Point(24, 592);
            this.pnlPagination.Name = "pnlPagination";
            this.pnlPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlPagination.Size = new System.Drawing.Size(952, 46);
            this.pnlPagination.TabIndex = 5;
            // lblCount
            this.lblCount.Dock = System.Windows.Forms.DockStyle.Left;
            this.lblCount.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblCount.Location = new System.Drawing.Point(14, 8);
            this.lblCount.Name = "lblCount";
            this.lblCount.Size = new System.Drawing.Size(240, 30);
            this.lblCount.TabIndex = 0;
            this.lblCount.Text = "Showing 0 of 0";
            this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // flpPager
            this.flpPager.AutoSize = true;
            this.flpPager.BackColor = System.Drawing.Color.White;
            this.flpPager.Controls.Add(this.btnPrev);
            this.flpPager.Controls.Add(this.lblPageInfo);
            this.flpPager.Controls.Add(this.btnNext);
            this.flpPager.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpPager.Location = new System.Drawing.Point(680, 8);
            this.flpPager.Name = "flpPager";
            this.flpPager.Size = new System.Drawing.Size(258, 30);
            this.flpPager.TabIndex = 1;
            this.flpPager.WrapContents = false;
            // btnPrev
            this.btnPrev.BackColor = System.Drawing.Color.White;
            this.btnPrev.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnPrev.Enabled = false;
            this.btnPrev.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnPrev.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPrev.Location = new System.Drawing.Point(0, 0);
            this.btnPrev.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.Size = new System.Drawing.Size(80, 30);
            this.btnPrev.TabIndex = 0;
            this.btnPrev.Text = "Previous";
            this.btnPrev.UseVisualStyleBackColor = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);
            // lblPageInfo
            this.lblPageInfo.AutoSize = true;
            this.lblPageInfo.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblPageInfo.Location = new System.Drawing.Point(96, 6);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(8, 6, 8, 0);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(74, 17);
            this.lblPageInfo.TabIndex = 1;
            this.lblPageInfo.Text = "Page 1 of 1";
            // btnNext
            this.btnNext.BackColor = System.Drawing.Color.White;
            this.btnNext.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnNext.Enabled = false;
            this.btnNext.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnNext.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNext.Location = new System.Drawing.Point(178, 0);
            this.btnNext.Margin = new System.Windows.Forms.Padding(0);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(72, 30);
            this.btnNext.TabIndex = 2;
            this.btnNext.Text = "Next";
            this.btnNext.UseVisualStyleBackColor = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // SubscriptionsPage
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.dgvItems);
            this.Controls.Add(this.flpActions);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Controls.Add(this.pnlPagination);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "SubscriptionsPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.flpActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.pnlPagination.PerformLayout();
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
