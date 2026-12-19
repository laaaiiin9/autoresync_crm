namespace AutoResync.Views.Tenant.Branches
{
    partial class BranchesPage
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
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Panel pnlQuota;
        private System.Windows.Forms.Label lblPlanQuota;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvBranches;
        private System.Windows.Forms.DataGridViewTextBoxColumn colId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAddress;
        private System.Windows.Forms.DataGridViewTextBoxColumn colContact;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCreatedAt;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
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
            this.btnAdd = new System.Windows.Forms.Button();
            this.cboRecordScope = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.pnlQuota = new System.Windows.Forms.Panel();
            this.lblPlanQuota = new System.Windows.Forms.Label();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.btnRestore = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvBranches = new System.Windows.Forms.DataGridView();
            this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAddress = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colContact = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCreatedAt = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.pnlQuota.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBranches)).BeginInit();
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
            this.lblTitle.Size = new System.Drawing.Size(104, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Branches";

            // lblSubtitle
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(272, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Manage repair shop branches and locations.";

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
            this.pnlToolbar.Controls.Add(this.btnAdd);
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

            // btnAdd
            this.btnAdd.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnAdd.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAdd.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAdd.ForeColor = System.Drawing.Color.White;
            this.btnAdd.Location = new System.Drawing.Point(804, 10);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(136, 32);
            this.btnAdd.TabIndex = 3;
            this.btnAdd.Text = "+ Add Branch";
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);

            // pnlQuota
            this.pnlQuota.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.pnlQuota.Controls.Add(this.lblPlanQuota);
            this.pnlQuota.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlQuota.Location = new System.Drawing.Point(24, 160);
            this.pnlQuota.Name = "pnlQuota";
            this.pnlQuota.Padding = new System.Windows.Forms.Padding(12, 6, 12, 6);
            this.pnlQuota.Size = new System.Drawing.Size(952, 30);
            this.pnlQuota.TabIndex = 3;

            // lblPlanQuota
            this.lblPlanQuota.AutoSize = true;
            this.lblPlanQuota.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.lblPlanQuota.ForeColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.lblPlanQuota.Location = new System.Drawing.Point(12, 7);
            this.lblPlanQuota.Name = "lblPlanQuota";
            this.lblPlanQuota.Size = new System.Drawing.Size(244, 15);
            this.lblPlanQuota.TabIndex = 0;
            this.lblPlanQuota.Text = "Subscription Plan Branch Allowance";

            // flpActions
            this.flpActions.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpActions.Controls.Add(this.btnEdit);
            this.flpActions.Controls.Add(this.btnDeactivate);
            this.flpActions.Controls.Add(this.btnRestore);
            this.flpActions.Controls.Add(this.btnRefresh);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpActions.Location = new System.Drawing.Point(24, 190);
            this.flpActions.Name = "flpActions";
            this.flpActions.Padding = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this.flpActions.Size = new System.Drawing.Size(952, 46);
            this.flpActions.TabIndex = 4;
            this.flpActions.WrapContents = false;

            // btnEdit
            this.btnEdit.BackColor = System.Drawing.Color.White;
            this.btnEdit.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEdit.Enabled = false;
            this.btnEdit.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEdit.Location = new System.Drawing.Point(0, 8);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(78, 30);
            this.btnEdit.TabIndex = 0;
            this.btnEdit.Text = "Edit";
            this.btnEdit.UseVisualStyleBackColor = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);

            // btnDeactivate
            this.btnDeactivate.BackColor = System.Drawing.Color.White;
            this.btnDeactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDeactivate.Enabled = false;
            this.btnDeactivate.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnDeactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeactivate.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnDeactivate.Location = new System.Drawing.Point(86, 8);
            this.btnDeactivate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Size = new System.Drawing.Size(96, 30);
            this.btnDeactivate.TabIndex = 1;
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
            this.btnRestore.Location = new System.Drawing.Point(190, 8);
            this.btnRestore.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(84, 30);
            this.btnRestore.TabIndex = 2;
            this.btnRestore.Text = "Restore";
            this.btnRestore.UseVisualStyleBackColor = false;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);

            // btnRefresh
            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Location = new System.Drawing.Point(282, 8);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(82, 30);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            // dgvBranches
            this.dgvBranches.AllowUserToAddRows = false;
            this.dgvBranches.AllowUserToDeleteRows = false;
            this.dgvBranches.AutoGenerateColumns = false;
            this.dgvBranches.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvBranches.BackgroundColor = System.Drawing.Color.White;
            this.dgvBranches.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvBranches.ColumnHeadersHeight = 36;
            this.dgvBranches.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colId,
                this.colName,
                this.colAddress,
                this.colContact,
                this.colCreatedAt,
                this.colStatus
            });
            this.dgvBranches.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvBranches.Location = new System.Drawing.Point(24, 236);
            this.dgvBranches.MultiSelect = false;
            this.dgvBranches.Name = "dgvBranches";
            this.dgvBranches.ReadOnly = true;
            this.dgvBranches.RowHeadersVisible = false;
            this.dgvBranches.RowTemplate.Height = 34;
            this.dgvBranches.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvBranches.Size = new System.Drawing.Size(952, 356);
            this.dgvBranches.TabIndex = 5;
            this.dgvBranches.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvBranches_CellFormatting);
            this.dgvBranches.SelectionChanged += new System.EventHandler(this.dgvBranches_SelectionChanged);

            this.colId.DataPropertyName = "Id";
            this.colId.FillWeight = 38F;
            this.colId.HeaderText = "ID";
            this.colId.Name = "colId";
            this.colId.ReadOnly = true;

            this.colName.DataPropertyName = "Name";
            this.colName.FillWeight = 155F;
            this.colName.HeaderText = "Branch Name";
            this.colName.Name = "colName";
            this.colName.ReadOnly = true;

            this.colAddress.DataPropertyName = "Address";
            this.colAddress.FillWeight = 190F;
            this.colAddress.HeaderText = "Address";
            this.colAddress.Name = "colAddress";
            this.colAddress.ReadOnly = true;

            this.colContact.DataPropertyName = "ContactNumber";
            this.colContact.FillWeight = 110F;
            this.colContact.HeaderText = "Contact";
            this.colContact.Name = "colContact";
            this.colContact.ReadOnly = true;

            this.colCreatedAt.DataPropertyName = "CreatedAt";
            this.colCreatedAt.FillWeight = 90F;
            this.colCreatedAt.HeaderText = "Created Date";
            this.colCreatedAt.Name = "colCreatedAt";
            this.colCreatedAt.ReadOnly = true;

            this.colStatus.DataPropertyName = "StatusDisplay";
            this.colStatus.FillWeight = 75F;
            this.colStatus.HeaderText = "Status";
            this.colStatus.Name = "colStatus";
            this.colStatus.ReadOnly = true;

            // pnlPagination
            this.pnlPagination.BackColor = System.Drawing.Color.White;
            this.pnlPagination.Controls.Add(this.flpPager);
            this.pnlPagination.Controls.Add(this.lblCount);
            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Location = new System.Drawing.Point(24, 592);
            this.pnlPagination.Name = "pnlPagination";
            this.pnlPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlPagination.Size = new System.Drawing.Size(952, 46);
            this.pnlPagination.TabIndex = 6;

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

            // BranchesPage
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.dgvBranches);
            this.Controls.Add(this.flpActions);
            this.Controls.Add(this.pnlQuota);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Controls.Add(this.pnlPagination);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "BranchesPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.pnlQuota.ResumeLayout(false);
            this.pnlQuota.PerformLayout();
            this.flpActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvBranches)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.pnlPagination.PerformLayout();
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
