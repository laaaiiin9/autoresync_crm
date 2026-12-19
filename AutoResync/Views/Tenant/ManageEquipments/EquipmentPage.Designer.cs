namespace AutoResync.Views.Tenant.Equipment
{
    partial class EquipmentPage
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblError;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabInventory;
        private System.Windows.Forms.TabPage tabRequests;
        // Inventory tab controls
        private System.Windows.Forms.Panel pnlToolbar;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.ComboBox cboRecordScope;
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvEquipment;
        private System.Windows.Forms.DataGridViewTextBoxColumn colId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCategory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCondition;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAvailable;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.Panel pnlPagination;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.FlowLayoutPanel flpPager;
        private System.Windows.Forms.Button btnPrev;
        private System.Windows.Forms.Label lblPageInfo;
        private System.Windows.Forms.Button btnNext;
        // Requests & Returns tab controls
        private System.Windows.Forms.FlowLayoutPanel flpReqActions;
        private System.Windows.Forms.Button btnRequestTool;
        private System.Windows.Forms.Button btnApproveRequest;
        private System.Windows.Forms.Button btnSubmitReturn;
        private System.Windows.Forms.Button btnReturnTool;
        private System.Windows.Forms.Button btnReqRefresh;
        private System.Windows.Forms.DataGridView dgvRequests;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqBy;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqPurpose;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqQty;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqReturnedDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReqRemarks;
        private System.Windows.Forms.Panel pnlReqPagination;
        private System.Windows.Forms.Label lblReqCount;
        private System.Windows.Forms.FlowLayoutPanel flpReqPager;
        private System.Windows.Forms.Button btnReqPrev;
        private System.Windows.Forms.Label lblReqPageInfo;
        private System.Windows.Forms.Button btnReqNext;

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
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabInventory = new System.Windows.Forms.TabPage();
            this.tabRequests = new System.Windows.Forms.TabPage();
            this.pnlToolbar = new System.Windows.Forms.Panel();
            this.btnAdd = new System.Windows.Forms.Button();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.cboRecordScope = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.btnRestore = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvEquipment = new System.Windows.Forms.DataGridView();
            this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCategory = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCondition = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAvailable = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.flpReqActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRequestTool = new System.Windows.Forms.Button();
            this.btnApproveRequest = new System.Windows.Forms.Button();
            this.btnSubmitReturn = new System.Windows.Forms.Button();
            this.btnReturnTool = new System.Windows.Forms.Button();
            this.btnReqRefresh = new System.Windows.Forms.Button();
            this.dgvRequests = new System.Windows.Forms.DataGridView();
            this.colReqNo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqPurpose = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqReturnedDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReqRemarks = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlReqPagination = new System.Windows.Forms.Panel();
            this.flpReqPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnReqPrev = new System.Windows.Forms.Button();
            this.lblReqPageInfo = new System.Windows.Forms.Label();
            this.btnReqNext = new System.Windows.Forms.Button();
            this.lblReqCount = new System.Windows.Forms.Label();

            this.pnlHeader.SuspendLayout();
            this.tabControl.SuspendLayout();
            this.tabInventory.SuspendLayout();
            this.tabRequests.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvEquipment)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.flpReqActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRequests)).BeginInit();
            this.pnlReqPagination.SuspendLayout();
            this.flpReqPager.SuspendLayout();
            this.SuspendLayout();

            // pnlHeader
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(24, 18);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(952, 56);
            this.pnlHeader.TabIndex = 0;

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(196, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Tools & Equipment";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(45, 79, 102);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(450, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Manage reusable shop tools, availability, condition, and borrow/return requests.";

            // lblError
            this.lblError.BackColor = System.Drawing.Color.FromArgb(253, 236, 236);
            this.lblError.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(153, 43, 43);
            this.lblError.Location = new System.Drawing.Point(24, 74);
            this.lblError.Name = "lblError";
            this.lblError.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.lblError.Size = new System.Drawing.Size(952, 34);
            this.lblError.TabIndex = 1;
            this.lblError.Visible = false;

            // tabControl
            this.tabControl.Controls.Add(this.tabInventory);
            this.tabControl.Controls.Add(this.tabRequests);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Location = new System.Drawing.Point(24, 108);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(952, 530);
            this.tabControl.TabIndex = 2;
            this.tabControl.SelectedIndexChanged += new System.EventHandler(this.tabControl_SelectedIndexChanged);

            // tabInventory
            this.tabInventory.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.tabInventory.Controls.Add(this.dgvEquipment);
            this.tabInventory.Controls.Add(this.flpActions);
            this.tabInventory.Controls.Add(this.pnlToolbar);
            this.tabInventory.Controls.Add(this.pnlPagination);
            this.tabInventory.Location = new System.Drawing.Point(4, 26);
            this.tabInventory.Name = "tabInventory";
            this.tabInventory.Padding = new System.Windows.Forms.Padding(4, 8, 4, 4);
            this.tabInventory.Size = new System.Drawing.Size(944, 500);
            this.tabInventory.TabIndex = 0;
            this.tabInventory.Text = "Equipment Inventory";

            // pnlToolbar
            this.pnlToolbar.BackColor = System.Drawing.Color.White;
            this.pnlToolbar.Controls.Add(this.btnAdd);
            this.pnlToolbar.Controls.Add(this.cboBranch);
            this.pnlToolbar.Controls.Add(this.cboStatus);
            this.pnlToolbar.Controls.Add(this.cboRecordScope);
            this.pnlToolbar.Controls.Add(this.btnSearch);
            this.pnlToolbar.Controls.Add(this.txtSearch);
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Location = new System.Drawing.Point(4, 8);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.pnlToolbar.Size = new System.Drawing.Size(936, 52);
            this.pnlToolbar.TabIndex = 0;

            this.txtSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtSearch.Location = new System.Drawing.Point(12, 13);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(190, 24);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);

            this.btnSearch.BackColor = System.Drawing.Color.White;
            this.btnSearch.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSearch.Location = new System.Drawing.Point(210, 11);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(74, 28);
            this.btnSearch.TabIndex = 1;
            this.btnSearch.Text = "Search";
            this.btnSearch.UseVisualStyleBackColor = false;
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);

            this.cboRecordScope.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRecordScope.FormattingEnabled = true;
            this.cboRecordScope.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
            this.cboRecordScope.Location = new System.Drawing.Point(292, 13);
            this.cboRecordScope.Name = "cboRecordScope";
            this.cboRecordScope.Size = new System.Drawing.Size(116, 24);
            this.cboRecordScope.TabIndex = 2;
            this.cboRecordScope.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.FormattingEnabled = true;
            this.cboStatus.Items.AddRange(new object[] { "All Status", "Available", "InUse", "UnderMaintenance", "Damaged", "Retired" });
            this.cboStatus.Location = new System.Drawing.Point(416, 13);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.Size = new System.Drawing.Size(130, 24);
            this.cboStatus.TabIndex = 3;
            this.cboStatus.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.FormattingEnabled = true;
            this.cboBranch.Location = new System.Drawing.Point(554, 13);
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.Size = new System.Drawing.Size(140, 24);
            this.cboBranch.TabIndex = 4;
            this.cboBranch.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.btnAdd.BackColor = System.Drawing.Color.FromArgb(59, 116, 135);
            this.btnAdd.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAdd.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAdd.ForeColor = System.Drawing.Color.White;
            this.btnAdd.Location = new System.Drawing.Point(780, 10);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(144, 32);
            this.btnAdd.TabIndex = 5;
            this.btnAdd.Text = "+ Add Equipment";
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);

            // flpActions
            this.flpActions.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.flpActions.Controls.Add(this.btnEdit);
            this.flpActions.Controls.Add(this.btnDeactivate);
            this.flpActions.Controls.Add(this.btnRestore);
            this.flpActions.Controls.Add(this.btnRefresh);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpActions.Location = new System.Drawing.Point(4, 60);
            this.flpActions.Name = "flpActions";
            this.flpActions.Padding = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this.flpActions.Size = new System.Drawing.Size(936, 46);
            this.flpActions.TabIndex = 1;
            this.flpActions.WrapContents = false;

            this.btnEdit.BackColor = System.Drawing.Color.White;
            this.btnEdit.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEdit.Enabled = false;
            this.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEdit.Location = new System.Drawing.Point(0, 8);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(78, 30);
            this.btnEdit.TabIndex = 0;
            this.btnEdit.Text = "Edit";
            this.btnEdit.UseVisualStyleBackColor = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);

            this.btnDeactivate.BackColor = System.Drawing.Color.White;
            this.btnDeactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDeactivate.Enabled = false;
            this.btnDeactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeactivate.ForeColor = System.Drawing.Color.FromArgb(184, 66, 66);
            this.btnDeactivate.Location = new System.Drawing.Point(86, 8);
            this.btnDeactivate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Size = new System.Drawing.Size(96, 30);
            this.btnDeactivate.TabIndex = 1;
            this.btnDeactivate.Text = "Deactivate";
            this.btnDeactivate.UseVisualStyleBackColor = false;
            this.btnDeactivate.Click += new System.EventHandler(this.btnDeactivate_Click);

            this.btnRestore.BackColor = System.Drawing.Color.White;
            this.btnRestore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRestore.Enabled = false;
            this.btnRestore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRestore.ForeColor = System.Drawing.Color.FromArgb(46, 125, 107);
            this.btnRestore.Location = new System.Drawing.Point(190, 8);
            this.btnRestore.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(84, 30);
            this.btnRestore.TabIndex = 2;
            this.btnRestore.Text = "Restore";
            this.btnRestore.UseVisualStyleBackColor = false;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);

            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Location = new System.Drawing.Point(282, 8);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(82, 30);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            // dgvEquipment
            this.dgvEquipment.AllowUserToAddRows = false;
            this.dgvEquipment.AllowUserToDeleteRows = false;
            this.dgvEquipment.AutoGenerateColumns = false;
            this.dgvEquipment.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvEquipment.BackgroundColor = System.Drawing.Color.White;
            this.dgvEquipment.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvEquipment.ColumnHeadersHeight = 40;
            this.dgvEquipment.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colId, this.colName, this.colCategory, this.colCondition, this.colAvailable, this.colStatus
            });
            this.dgvEquipment.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvEquipment.Location = new System.Drawing.Point(4, 106);
            this.dgvEquipment.MultiSelect = false;
            this.dgvEquipment.Name = "dgvEquipment";
            this.dgvEquipment.ReadOnly = true;
            this.dgvEquipment.RowHeadersVisible = false;
            this.dgvEquipment.RowTemplate.Height = 36;
            this.dgvEquipment.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvEquipment.Size = new System.Drawing.Size(936, 344);
            this.dgvEquipment.TabIndex = 2;
            this.dgvEquipment.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvEquipment_CellFormatting);
            this.dgvEquipment.SelectionChanged += new System.EventHandler(this.dgvEquipment_SelectionChanged);

            this.colId.DataPropertyName = "Id"; this.colId.FillWeight = 40F; this.colId.HeaderText = "ID"; this.colId.Name = "colId"; this.colId.ReadOnly = true;
            this.colName.DataPropertyName = "Name"; this.colName.FillWeight = 175F; this.colName.HeaderText = "Name"; this.colName.Name = "colName"; this.colName.ReadOnly = true;
            this.colCategory.DataPropertyName = "Category"; this.colCategory.FillWeight = 115F; this.colCategory.HeaderText = "Category"; this.colCategory.Name = "colCategory"; this.colCategory.ReadOnly = true;
            this.colCondition.DataPropertyName = "Condition"; this.colCondition.FillWeight = 90F; this.colCondition.HeaderText = "Condition"; this.colCondition.Name = "colCondition"; this.colCondition.ReadOnly = true;
            this.colAvailable.DataPropertyName = "AvailableQuantity"; this.colAvailable.FillWeight = 75F; this.colAvailable.HeaderText = "Available"; this.colAvailable.Name = "colAvailable"; this.colAvailable.ReadOnly = true;
            this.colStatus.DataPropertyName = "Status"; this.colStatus.FillWeight = 90F; this.colStatus.HeaderText = "Status"; this.colStatus.Name = "colStatus"; this.colStatus.ReadOnly = true;

            // pnlPagination
            this.pnlPagination.BackColor = System.Drawing.Color.White;
            this.pnlPagination.Controls.Add(this.flpPager);
            this.pnlPagination.Controls.Add(this.lblCount);
            this.pnlPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlPagination.Location = new System.Drawing.Point(4, 450);
            this.pnlPagination.Name = "pnlPagination";
            this.pnlPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlPagination.Size = new System.Drawing.Size(936, 46);
            this.pnlPagination.TabIndex = 3;

            this.lblCount.Dock = System.Windows.Forms.DockStyle.Left;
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
            this.flpPager.Location = new System.Drawing.Point(664, 8);
            this.flpPager.Name = "flpPager";
            this.flpPager.Size = new System.Drawing.Size(258, 30);
            this.flpPager.TabIndex = 1;
            this.flpPager.WrapContents = false;

            this.btnPrev.BackColor = System.Drawing.Color.White;
            this.btnPrev.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnPrev.Enabled = false;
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
            this.lblPageInfo.Location = new System.Drawing.Point(96, 6);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(8, 6, 8, 0);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(74, 17);
            this.lblPageInfo.TabIndex = 1;
            this.lblPageInfo.Text = "Page 1 of 1";

            this.btnNext.BackColor = System.Drawing.Color.White;
            this.btnNext.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnNext.Enabled = false;
            this.btnNext.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNext.Location = new System.Drawing.Point(178, 0);
            this.btnNext.Margin = new System.Windows.Forms.Padding(0);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(72, 30);
            this.btnNext.TabIndex = 2;
            this.btnNext.Text = "Next";
            this.btnNext.UseVisualStyleBackColor = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);

            // tabRequests (Tool Requests & Returns)
            this.tabRequests.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.tabRequests.Controls.Add(this.dgvRequests);
            this.tabRequests.Controls.Add(this.flpReqActions);
            this.tabRequests.Controls.Add(this.pnlReqPagination);
            this.tabRequests.Location = new System.Drawing.Point(4, 26);
            this.tabRequests.Name = "tabRequests";
            this.tabRequests.Padding = new System.Windows.Forms.Padding(4, 8, 4, 4);
            this.tabRequests.Size = new System.Drawing.Size(944, 500);
            this.tabRequests.TabIndex = 1;
            this.tabRequests.Text = "Tool Requests & Returns";

            this.flpReqActions.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.flpReqActions.Controls.Add(this.btnRequestTool);
            this.flpReqActions.Controls.Add(this.btnApproveRequest);
            this.flpReqActions.Controls.Add(this.btnSubmitReturn);
            this.flpReqActions.Controls.Add(this.btnReturnTool);
            this.flpReqActions.Controls.Add(this.btnReqRefresh);
            this.flpReqActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpReqActions.Location = new System.Drawing.Point(4, 8);
            this.flpReqActions.Name = "flpReqActions";
            this.flpReqActions.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this.flpReqActions.Size = new System.Drawing.Size(936, 44);
            this.flpReqActions.TabIndex = 0;
            this.flpReqActions.WrapContents = false;

            this.btnRequestTool.BackColor = System.Drawing.Color.FromArgb(59, 116, 135);
            this.btnRequestTool.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRequestTool.FlatAppearance.BorderSize = 0;
            this.btnRequestTool.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRequestTool.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnRequestTool.ForeColor = System.Drawing.Color.White;
            this.btnRequestTool.Location = new System.Drawing.Point(0, 4);
            this.btnRequestTool.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnRequestTool.Name = "btnRequestTool";
            this.btnRequestTool.Size = new System.Drawing.Size(136, 32);
            this.btnRequestTool.TabIndex = 0;
            this.btnRequestTool.Text = "+ Request Tool";
            this.btnRequestTool.UseVisualStyleBackColor = false;
            this.btnRequestTool.Click += new System.EventHandler(this.btnRequestTool_Click);

            this.btnApproveRequest.BackColor = System.Drawing.Color.White;
            this.btnApproveRequest.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnApproveRequest.Enabled = false;
            this.btnApproveRequest.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnApproveRequest.ForeColor = System.Drawing.Color.FromArgb(46, 125, 107);
            this.btnApproveRequest.Location = new System.Drawing.Point(144, 4);
            this.btnApproveRequest.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnApproveRequest.Name = "btnApproveRequest";
            this.btnApproveRequest.Size = new System.Drawing.Size(132, 32);
            this.btnApproveRequest.TabIndex = 1;
            this.btnApproveRequest.Text = "Approve & Issue";
            this.btnApproveRequest.UseVisualStyleBackColor = false;
            this.btnApproveRequest.Click += new System.EventHandler(this.btnApproveRequest_Click);

            this.btnSubmitReturn.BackColor = System.Drawing.Color.White;
            this.btnSubmitReturn.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSubmitReturn.Enabled = false;
            this.btnSubmitReturn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSubmitReturn.Location = new System.Drawing.Point(284, 4);
            this.btnSubmitReturn.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnSubmitReturn.Name = "btnSubmitReturn";
            this.btnSubmitReturn.Size = new System.Drawing.Size(124, 32);
            this.btnSubmitReturn.TabIndex = 2;
            this.btnSubmitReturn.Text = "Submit Return";
            this.btnSubmitReturn.UseVisualStyleBackColor = false;
            this.btnSubmitReturn.Click += new System.EventHandler(this.btnSubmitReturn_Click);

            this.btnReturnTool.BackColor = System.Drawing.Color.White;
            this.btnReturnTool.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReturnTool.Enabled = false;
            this.btnReturnTool.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReturnTool.Location = new System.Drawing.Point(416, 4);
            this.btnReturnTool.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnReturnTool.Name = "btnReturnTool";
            this.btnReturnTool.Size = new System.Drawing.Size(124, 32);
            this.btnReturnTool.TabIndex = 3;
            this.btnReturnTool.Text = "Verify Return";
            this.btnReturnTool.UseVisualStyleBackColor = false;
            this.btnReturnTool.Click += new System.EventHandler(this.btnReturnTool_Click);

            this.btnReqRefresh.BackColor = System.Drawing.Color.White;
            this.btnReqRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReqRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReqRefresh.Location = new System.Drawing.Point(416, 4);
            this.btnReqRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnReqRefresh.Name = "btnReqRefresh";
            this.btnReqRefresh.Size = new System.Drawing.Size(82, 32);
            this.btnReqRefresh.TabIndex = 3;
            this.btnReqRefresh.Text = "Refresh";
            this.btnReqRefresh.UseVisualStyleBackColor = false;
            this.btnReqRefresh.Click += new System.EventHandler(this.btnReqRefresh_Click);

            this.dgvRequests.AllowUserToAddRows = false;
            this.dgvRequests.AllowUserToDeleteRows = false;
            this.dgvRequests.AutoGenerateColumns = false;
            this.dgvRequests.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvRequests.BackgroundColor = System.Drawing.Color.White;
            this.dgvRequests.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvRequests.ColumnHeadersHeight = 40;
            this.dgvRequests.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colReqNo, this.colReqBy, this.colReqPurpose, this.colReqQty, this.colReqDate, this.colReqReturnedDate, this.colReqStatus, this.colReqRemarks
            });
            this.dgvRequests.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvRequests.Location = new System.Drawing.Point(4, 52);
            this.dgvRequests.MultiSelect = false;
            this.dgvRequests.Name = "dgvRequests";
            this.dgvRequests.ReadOnly = true;
            this.dgvRequests.RowHeadersVisible = false;
            this.dgvRequests.RowTemplate.Height = 36;
            this.dgvRequests.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRequests.Size = new System.Drawing.Size(936, 398);
            this.dgvRequests.TabIndex = 1;
            this.dgvRequests.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvRequests_CellFormatting);
            this.dgvRequests.SelectionChanged += new System.EventHandler(this.dgvRequests_SelectionChanged);

            this.colReqNo.DataPropertyName = "RequestNumber"; this.colReqNo.FillWeight = 115F; this.colReqNo.HeaderText = "Request No."; this.colReqNo.Name = "colReqNo"; this.colReqNo.ReadOnly = true;
            this.colReqBy.DataPropertyName = "RequestedByName"; this.colReqBy.FillWeight = 135F; this.colReqBy.HeaderText = "Requested By"; this.colReqBy.Name = "colReqBy"; this.colReqBy.ReadOnly = true;
            this.colReqPurpose.DataPropertyName = "Purpose"; this.colReqPurpose.FillWeight = 175F; this.colReqPurpose.HeaderText = "Purpose"; this.colReqPurpose.Name = "colReqPurpose"; this.colReqPurpose.ReadOnly = true;
            this.colReqQty.DataPropertyName = "TotalItems"; this.colReqQty.FillWeight = 55F; this.colReqQty.HeaderText = "Qty"; this.colReqQty.Name = "colReqQty"; this.colReqQty.ReadOnly = true;
            this.colReqDate.DataPropertyName = "RequestedAt"; this.colReqDate.FillWeight = 110F; this.colReqDate.HeaderText = "Requested Date"; this.colReqDate.Name = "colReqDate"; this.colReqDate.ReadOnly = true;
            this.colReqReturnedDate.DataPropertyName = "ReturnedAtDisplay"; this.colReqReturnedDate.FillWeight = 110F; this.colReqReturnedDate.HeaderText = "Returned Date"; this.colReqReturnedDate.Name = "colReqReturnedDate"; this.colReqReturnedDate.ReadOnly = true;
            this.colReqStatus.DataPropertyName = "Status"; this.colReqStatus.FillWeight = 90F; this.colReqStatus.HeaderText = "Status"; this.colReqStatus.Name = "colReqStatus"; this.colReqStatus.ReadOnly = true;
            this.colReqRemarks.DataPropertyName = "ReviewRemarks"; this.colReqRemarks.FillWeight = 140F; this.colReqRemarks.HeaderText = "Inspection / Remarks"; this.colReqRemarks.Name = "colReqRemarks"; this.colReqRemarks.ReadOnly = true;

            this.pnlReqPagination.BackColor = System.Drawing.Color.White;
            this.pnlReqPagination.Controls.Add(this.flpReqPager);
            this.pnlReqPagination.Controls.Add(this.lblReqCount);
            this.pnlReqPagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlReqPagination.Location = new System.Drawing.Point(4, 450);
            this.pnlReqPagination.Name = "pnlReqPagination";
            this.pnlReqPagination.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8);
            this.pnlReqPagination.Size = new System.Drawing.Size(936, 46);
            this.pnlReqPagination.TabIndex = 2;

            this.lblReqCount.Dock = System.Windows.Forms.DockStyle.Left;
            this.lblReqCount.Location = new System.Drawing.Point(14, 8);
            this.lblReqCount.Name = "lblReqCount";
            this.lblReqCount.Size = new System.Drawing.Size(240, 30);
            this.lblReqCount.TabIndex = 0;
            this.lblReqCount.Text = "Showing 0 of 0";
            this.lblReqCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            this.flpReqPager.AutoSize = true;
            this.flpReqPager.BackColor = System.Drawing.Color.White;
            this.flpReqPager.Controls.Add(this.btnReqPrev);
            this.flpReqPager.Controls.Add(this.lblReqPageInfo);
            this.flpReqPager.Controls.Add(this.btnReqNext);
            this.flpReqPager.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpReqPager.Location = new System.Drawing.Point(664, 8);
            this.flpReqPager.Name = "flpReqPager";
            this.flpReqPager.Size = new System.Drawing.Size(258, 30);
            this.flpReqPager.TabIndex = 1;
            this.flpReqPager.WrapContents = false;

            this.btnReqPrev.BackColor = System.Drawing.Color.White;
            this.btnReqPrev.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReqPrev.Enabled = false;
            this.btnReqPrev.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReqPrev.Location = new System.Drawing.Point(0, 0);
            this.btnReqPrev.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnReqPrev.Name = "btnReqPrev";
            this.btnReqPrev.Size = new System.Drawing.Size(80, 30);
            this.btnReqPrev.TabIndex = 0;
            this.btnReqPrev.Text = "Previous";
            this.btnReqPrev.UseVisualStyleBackColor = false;
            this.btnReqPrev.Click += new System.EventHandler(this.btnReqPrev_Click);

            this.lblReqPageInfo.AutoSize = true;
            this.lblReqPageInfo.Location = new System.Drawing.Point(96, 6);
            this.lblReqPageInfo.Margin = new System.Windows.Forms.Padding(8, 6, 8, 0);
            this.lblReqPageInfo.Name = "lblReqPageInfo";
            this.lblReqPageInfo.Size = new System.Drawing.Size(74, 17);
            this.lblReqPageInfo.TabIndex = 1;
            this.lblReqPageInfo.Text = "Page 1 of 1";

            this.btnReqNext.BackColor = System.Drawing.Color.White;
            this.btnReqNext.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReqNext.Enabled = false;
            this.btnReqNext.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReqNext.Location = new System.Drawing.Point(178, 0);
            this.btnReqNext.Margin = new System.Windows.Forms.Padding(0);
            this.btnReqNext.Name = "btnReqNext";
            this.btnReqNext.Size = new System.Drawing.Size(72, 30);
            this.btnReqNext.TabIndex = 2;
            this.btnReqNext.Text = "Next";
            this.btnReqNext.UseVisualStyleBackColor = false;
            this.btnReqNext.Click += new System.EventHandler(this.btnReqNext_Click);

            // EquipmentPage
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(237, 246, 243);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "EquipmentPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);

            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.tabControl.ResumeLayout(false);
            this.tabInventory.ResumeLayout(false);
            this.tabRequests.ResumeLayout(false);
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.flpActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvEquipment)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.flpReqActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRequests)).EndInit();
            this.pnlReqPagination.ResumeLayout(false);
            this.flpReqPager.ResumeLayout(false);
            this.flpReqPager.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
