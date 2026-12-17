namespace AutoResync.Views.Tenant.Inquiries
{
    partial class InquiriesPage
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
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.ComboBox cboConverted;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnExistingCustomer;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnFollowUp;
        private System.Windows.Forms.Button btnConvert;
        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvInquiries;
        private System.Windows.Forms.DataGridViewTextBoxColumn colId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRef;
        private System.Windows.Forms.DataGridViewTextBoxColumn colContact;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPhone;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSubject;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFollowUp;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomer;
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
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.cboConverted = new System.Windows.Forms.ComboBox();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.cboRecordScope = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnExistingCustomer = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnFollowUp = new System.Windows.Forms.Button();
            this.btnConvert = new System.Windows.Forms.Button();
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.btnRestore = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvInquiries = new System.Windows.Forms.DataGridView();
            this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRef = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colContact = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPhone = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSubject = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFollowUp = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvInquiries)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.SuspendLayout();

            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(952, 56);
            this.pnlHeader.TabIndex = 0;

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(208, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Customer Inquiries";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(442, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Track customer inquiries, log follow-ups, and convert leads into customers.";

            this.lblError.BackColor = System.Drawing.Color.FromArgb(254, 242, 242);
            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.lblError.Location = new System.Drawing.Point(24, 74);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.lblError.Size = new System.Drawing.Size(952, 34);
            this.lblError.TabIndex = 1;
            this.lblError.Visible = false;

            this.pnlToolbar.BackColor = System.Drawing.Color.White;
            this.pnlToolbar.Controls.Add(this.btnAdd);
            this.pnlToolbar.Controls.Add(this.cboBranch);
            this.pnlToolbar.Controls.Add(this.cboConverted);
            this.pnlToolbar.Controls.Add(this.cboStatus);
            this.pnlToolbar.Controls.Add(this.cboRecordScope);
            this.pnlToolbar.Controls.Add(this.btnSearch);
            this.pnlToolbar.Controls.Add(this.txtSearch);
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Location = new System.Drawing.Point(24, 108);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.pnlToolbar.Size = new System.Drawing.Size(952, 52);
            this.pnlToolbar.TabIndex = 2;

            this.txtSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtSearch.Location = new System.Drawing.Point(12, 13);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(165, 24);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);

            this.btnSearch.BackColor = System.Drawing.Color.White;
            this.btnSearch.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSearch.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSearch.Location = new System.Drawing.Point(183, 11);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(68, 28);
            this.btnSearch.TabIndex = 1;
            this.btnSearch.Text = "Search";
            this.btnSearch.UseVisualStyleBackColor = false;
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);

            this.cboRecordScope.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRecordScope.FormattingEnabled = true;
            this.cboRecordScope.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
            this.cboRecordScope.Location = new System.Drawing.Point(257, 13);
            this.cboRecordScope.Name = "cboRecordScope";
            this.cboRecordScope.Size = new System.Drawing.Size(108, 24);
            this.cboRecordScope.TabIndex = 2;
            this.cboRecordScope.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.FormattingEnabled = true;
            this.cboStatus.Items.AddRange(new object[] { "All Status", "New", "InProgress", "Resolved", "Closed" });
            this.cboStatus.Location = new System.Drawing.Point(371, 13);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.Size = new System.Drawing.Size(104, 24);
            this.cboStatus.TabIndex = 3;
            this.cboStatus.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboConverted.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboConverted.FormattingEnabled = true;
            this.cboConverted.Items.AddRange(new object[] { "All Leads", "Pending", "Converted" });
            this.cboConverted.Location = new System.Drawing.Point(481, 13);
            this.cboConverted.Name = "cboConverted";
            this.cboConverted.Size = new System.Drawing.Size(104, 24);
            this.cboConverted.TabIndex = 4;
            this.cboConverted.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.FormattingEnabled = true;
            this.cboBranch.Location = new System.Drawing.Point(591, 13);
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.Size = new System.Drawing.Size(130, 24);
            this.cboBranch.TabIndex = 5;
            this.cboBranch.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.btnAdd.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnAdd.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAdd.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAdd.ForeColor = System.Drawing.Color.White;
            this.btnAdd.Location = new System.Drawing.Point(792, 10);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(148, 32);
            this.btnAdd.TabIndex = 6;
            this.btnAdd.Text = "+ New Customer";
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);

            this.flpActions.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpActions.Controls.Add(this.btnExistingCustomer);
            this.flpActions.Controls.Add(this.btnEdit);
            this.flpActions.Controls.Add(this.btnFollowUp);
            this.flpActions.Controls.Add(this.btnConvert);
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

            this.btnExistingCustomer.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnExistingCustomer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnExistingCustomer.FlatAppearance.BorderSize = 0;
            this.btnExistingCustomer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExistingCustomer.ForeColor = System.Drawing.Color.White;
            this.btnExistingCustomer.Location = new System.Drawing.Point(0, 8);
            this.btnExistingCustomer.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnExistingCustomer.Name = "btnExistingCustomer";
            this.btnExistingCustomer.Size = new System.Drawing.Size(152, 30);
            this.btnExistingCustomer.TabIndex = 0;
            this.btnExistingCustomer.Text = "+ Existing Customer";
            this.btnExistingCustomer.UseVisualStyleBackColor = false;
            this.btnExistingCustomer.Click += new System.EventHandler(this.btnExistingCustomer_Click);

            this.btnEdit.BackColor = System.Drawing.Color.White;
            this.btnEdit.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEdit.Enabled = false;
            this.btnEdit.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEdit.Location = new System.Drawing.Point(160, 8);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(72, 30);
            this.btnEdit.TabIndex = 1;
            this.btnEdit.Text = "Edit";
            this.btnEdit.UseVisualStyleBackColor = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);

            this.btnFollowUp.BackColor = System.Drawing.Color.White;
            this.btnFollowUp.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnFollowUp.Enabled = false;
            this.btnFollowUp.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnFollowUp.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFollowUp.Location = new System.Drawing.Point(240, 8);
            this.btnFollowUp.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnFollowUp.Name = "btnFollowUp";
            this.btnFollowUp.Size = new System.Drawing.Size(118, 30);
            this.btnFollowUp.TabIndex = 2;
            this.btnFollowUp.Text = "Log Follow-up";
            this.btnFollowUp.UseVisualStyleBackColor = false;
            this.btnFollowUp.Click += new System.EventHandler(this.btnFollowUp_Click);

            this.btnConvert.BackColor = System.Drawing.Color.White;
            this.btnConvert.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnConvert.Enabled = false;
            this.btnConvert.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnConvert.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConvert.Location = new System.Drawing.Point(366, 8);
            this.btnConvert.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnConvert.Name = "btnConvert";
            this.btnConvert.Size = new System.Drawing.Size(145, 30);
            this.btnConvert.TabIndex = 3;
            this.btnConvert.Text = "Convert to Customer";
            this.btnConvert.UseVisualStyleBackColor = false;
            this.btnConvert.Click += new System.EventHandler(this.btnConvert_Click);

            this.btnDeactivate.BackColor = System.Drawing.Color.White;
            this.btnDeactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDeactivate.Enabled = false;
            this.btnDeactivate.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnDeactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeactivate.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnDeactivate.Location = new System.Drawing.Point(519, 8);
            this.btnDeactivate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Size = new System.Drawing.Size(92, 30);
            this.btnDeactivate.TabIndex = 4;
            this.btnDeactivate.Text = "Archive";
            this.btnDeactivate.UseVisualStyleBackColor = false;
            this.btnDeactivate.Click += new System.EventHandler(this.btnDeactivate_Click);

            this.btnRestore.BackColor = System.Drawing.Color.White;
            this.btnRestore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRestore.Enabled = false;
            this.btnRestore.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRestore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRestore.ForeColor = System.Drawing.Color.FromArgb(46, 158, 107);
            this.btnRestore.Location = new System.Drawing.Point(619, 8);
            this.btnRestore.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(78, 30);
            this.btnRestore.TabIndex = 5;
            this.btnRestore.Text = "Restore";
            this.btnRestore.UseVisualStyleBackColor = false;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);

            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Location = new System.Drawing.Point(705, 8);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(78, 30);
            this.btnRefresh.TabIndex = 6;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            this.dgvInquiries.AllowUserToAddRows = false;
            this.dgvInquiries.AllowUserToDeleteRows = false;
            this.dgvInquiries.AutoGenerateColumns = false;
            this.dgvInquiries.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvInquiries.BackgroundColor = System.Drawing.Color.White;
            this.dgvInquiries.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvInquiries.ColumnHeadersHeight = 36;
            this.dgvInquiries.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colId, this.colRef, this.colContact, this.colPhone, this.colSubject, this.colFollowUp, this.colCustomer, this.colStatus
            });
            this.dgvInquiries.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvInquiries.Location = new System.Drawing.Point(24, 206);
            this.dgvInquiries.MultiSelect = false;
            this.dgvInquiries.Name = "dgvInquiries";
            this.dgvInquiries.ReadOnly = true;
            this.dgvInquiries.RowHeadersVisible = false;
            this.dgvInquiries.RowTemplate.Height = 34;
            this.dgvInquiries.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvInquiries.Size = new System.Drawing.Size(952, 386);
            this.dgvInquiries.TabIndex = 4;
            this.dgvInquiries.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvInquiries_CellFormatting);
            this.dgvInquiries.SelectionChanged += new System.EventHandler(this.dgvInquiries_SelectionChanged);

            this.colId.DataPropertyName = "Id"; this.colId.FillWeight = 35F; this.colId.HeaderText = "ID"; this.colId.Name = "colId"; this.colId.ReadOnly = true;
            this.colRef.DataPropertyName = "ReferenceNumber"; this.colRef.FillWeight = 105F; this.colRef.HeaderText = "Reference"; this.colRef.Name = "colRef"; this.colRef.ReadOnly = true;
            this.colContact.DataPropertyName = "ContactName"; this.colContact.FillWeight = 105F; this.colContact.HeaderText = "Contact"; this.colContact.Name = "colContact"; this.colContact.ReadOnly = true;
            this.colPhone.DataPropertyName = "ContactNumber"; this.colPhone.FillWeight = 90F; this.colPhone.HeaderText = "Phone"; this.colPhone.Name = "colPhone"; this.colPhone.ReadOnly = true;
            this.colSubject.DataPropertyName = "Subject"; this.colSubject.FillWeight = 135F; this.colSubject.HeaderText = "Subject"; this.colSubject.Name = "colSubject"; this.colSubject.ReadOnly = true;
            this.colFollowUp.DataPropertyName = "FollowUpDisplay"; this.colFollowUp.FillWeight = 110F; this.colFollowUp.HeaderText = "Follow-Up"; this.colFollowUp.Name = "colFollowUp"; this.colFollowUp.ReadOnly = true;
            this.colCustomer.DataPropertyName = "ConvertedDisplay"; this.colCustomer.FillWeight = 75F; this.colCustomer.HeaderText = "Customer"; this.colCustomer.Name = "colCustomer"; this.colCustomer.ReadOnly = true;
            this.colStatus.DataPropertyName = "StatusDisplay"; this.colStatus.FillWeight = 80F; this.colStatus.HeaderText = "Status"; this.colStatus.Name = "colStatus"; this.colStatus.ReadOnly = true;

            this.pnlPagination.BackColor = System.Drawing.Color.White;
            this.pnlPagination.Controls.Add(this.flpPager);
            this.pnlPagination.Controls.Add(this.lblCount);
            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Location = new System.Drawing.Point(24, 592);
            this.pnlPagination.Name = "pnlPagination";
            this.pnlPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlPagination.Size = new System.Drawing.Size(952, 46);
            this.pnlPagination.TabIndex = 5;

            this.lblCount.Dock = System.Windows.Forms.DockStyle.Left;
            this.lblCount.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblCount.Location = new System.Drawing.Point(14, 8);
            this.lblCount.Name = "lblCount";
            this.lblCount.Size = new System.Drawing.Size(240, 30);
            this.lblCount.TabIndex = 0;
            this.lblCount.Text = "Showing 0 of 0";
            this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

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

            this.lblPageInfo.AutoSize = true;
            this.lblPageInfo.ForeColor = System.Drawing.Color.FromArgb(30, 42, 56);
            this.lblPageInfo.Location = new System.Drawing.Point(96, 6);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(8, 6, 8, 0);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(74, 17);
            this.lblPageInfo.TabIndex = 1;
            this.lblPageInfo.Text = "Page 1 of 1";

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

            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.dgvInquiries);
            this.Controls.Add(this.flpActions);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Controls.Add(this.pnlPagination);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "InquiriesPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.flpActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvInquiries)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
