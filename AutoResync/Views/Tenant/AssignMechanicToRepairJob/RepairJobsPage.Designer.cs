namespace AutoResync.Views.Tenant.RepairJobs
{
    partial class RepairJobsPage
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
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.ComboBox cboMechanic;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnUpdateStatus;
        private System.Windows.Forms.Button btnAddService;
        private System.Windows.Forms.Button btnAssignMechanic;
        private System.Windows.Forms.Button btnApplyDiscount;
        private System.Windows.Forms.Button btnDeactivate;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.DataGridView dgvRepairJobs;
        private System.Windows.Forms.DataGridViewTextBoxColumn colId;
        private System.Windows.Forms.DataGridViewTextBoxColumn colJobNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCustomer;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPlate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechanic;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPerf;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTotal;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRemarks;
        private System.Windows.Forms.Panel pnlPagination;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.FlowLayoutPanel flpPager;
        private System.Windows.Forms.Button btnPrev;
        private System.Windows.Forms.Label lblPageInfo;
        private System.Windows.Forms.Button btnNext;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabRepairJobs;
        private System.Windows.Forms.TabPage tabMechanicPerf;
        private System.Windows.Forms.Panel pnlMechToolbar;
        private System.Windows.Forms.Label lblMechSummary;
        private System.Windows.Forms.Button btnRefreshMech;
        private System.Windows.Forms.Panel pnlMechChartHost;
        private System.Windows.Forms.DataGridView dgvMechanicPerf;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechBranch;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechActive;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechCompleted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechRate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechRating;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechPerf;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMechAvail;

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
            this.cboMechanic = new System.Windows.Forms.ComboBox();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.cboRecordScope = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnUpdateStatus = new System.Windows.Forms.Button();
            this.btnAddService = new System.Windows.Forms.Button();
            this.btnAssignMechanic = new System.Windows.Forms.Button();
            this.btnApplyDiscount = new System.Windows.Forms.Button();
            this.btnDeactivate = new System.Windows.Forms.Button();
            this.btnRestore = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.dgvRepairJobs = new System.Windows.Forms.DataGridView();
            this.colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colJobNo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPlate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechanic = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPerf = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTotal = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRemarks = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlPagination = new System.Windows.Forms.Panel();
            this.flpPager = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrev = new System.Windows.Forms.Button();
            this.lblPageInfo = new System.Windows.Forms.Label();
            this.btnNext = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabRepairJobs = new System.Windows.Forms.TabPage();
            this.tabMechanicPerf = new System.Windows.Forms.TabPage();
            this.pnlMechToolbar = new System.Windows.Forms.Panel();
            this.lblMechSummary = new System.Windows.Forms.Label();
            this.btnRefreshMech = new System.Windows.Forms.Button();
            this.pnlMechChartHost = new System.Windows.Forms.Panel();
            this.dgvMechanicPerf = new System.Windows.Forms.DataGridView();
            this.colMechName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechBranch = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechActive = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechCompleted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechRate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechRating = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechPerf = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMechAvail = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRepairJobs)).BeginInit();
            this.pnlPagination.SuspendLayout();
            this.flpPager.SuspendLayout();
            this.tabControl.SuspendLayout();
            this.tabRepairJobs.SuspendLayout();
            this.tabMechanicPerf.SuspendLayout();
            this.pnlMechToolbar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMechanicPerf)).BeginInit();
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
            this.lblTitle.Size = new System.Drawing.Size(134, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Repair Jobs";

            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(108, 122, 137);
            this.lblSubtitle.Location = new System.Drawing.Point(2, 32);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(512, 17);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Manage repair jobs, mechanic assignments & performance, services, and repair progress.";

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
            this.pnlToolbar.Controls.Add(this.cboMechanic);
            this.pnlToolbar.Controls.Add(this.cboBranch);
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
            this.txtSearch.Size = new System.Drawing.Size(150, 24);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);

            this.btnSearch.BackColor = System.Drawing.Color.White;
            this.btnSearch.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSearch.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSearch.Location = new System.Drawing.Point(168, 11);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(64, 28);
            this.btnSearch.TabIndex = 1;
            this.btnSearch.Text = "Search";
            this.btnSearch.UseVisualStyleBackColor = false;
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);

            this.cboRecordScope.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRecordScope.FormattingEnabled = true;
            this.cboRecordScope.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
            this.cboRecordScope.Location = new System.Drawing.Point(238, 13);
            this.cboRecordScope.Name = "cboRecordScope";
            this.cboRecordScope.Size = new System.Drawing.Size(104, 24);
            this.cboRecordScope.TabIndex = 2;
            this.cboRecordScope.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.FormattingEnabled = true;
            this.cboStatus.Items.AddRange(new object[] { "All Status", "Pending", "Assigned", "InProgress", "OnHold", "AwaitingApproval", "Completed", "Cancelled" });
            this.cboStatus.Location = new System.Drawing.Point(348, 13);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.Size = new System.Drawing.Size(118, 24);
            this.cboStatus.TabIndex = 3;
            this.cboStatus.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.FormattingEnabled = true;
            this.cboBranch.Location = new System.Drawing.Point(472, 13);
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.Size = new System.Drawing.Size(124, 24);
            this.cboBranch.TabIndex = 4;
            this.cboBranch.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.cboMechanic.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboMechanic.FormattingEnabled = true;
            this.cboMechanic.Location = new System.Drawing.Point(602, 13);
            this.cboMechanic.Name = "cboMechanic";
            this.cboMechanic.Size = new System.Drawing.Size(134, 24);
            this.cboMechanic.TabIndex = 5;
            this.cboMechanic.SelectedIndexChanged += new System.EventHandler(this.Filter_SelectedIndexChanged);

            this.btnAdd.BackColor = System.Drawing.Color.FromArgb(46, 125, 225);
            this.btnAdd.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAdd.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnAdd.ForeColor = System.Drawing.Color.White;
            this.btnAdd.Location = new System.Drawing.Point(796, 10);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(144, 32);
            this.btnAdd.TabIndex = 6;
            this.btnAdd.Text = "+ Add Repair Job";
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);

            this.flpActions.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.flpActions.Controls.Add(this.btnEdit);
            this.flpActions.Controls.Add(this.btnUpdateStatus);
            this.flpActions.Controls.Add(this.btnAddService);
            this.flpActions.Controls.Add(this.btnAssignMechanic);
            this.flpActions.Controls.Add(this.btnApplyDiscount);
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

            this.btnEdit.BackColor = System.Drawing.Color.White;
            this.btnEdit.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEdit.Enabled = false;
            this.btnEdit.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEdit.Location = new System.Drawing.Point(0, 8);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(64, 30);
            this.btnEdit.TabIndex = 0;
            this.btnEdit.Text = "Edit";
            this.btnEdit.UseVisualStyleBackColor = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);

            this.btnUpdateStatus.BackColor = System.Drawing.Color.White;
            this.btnUpdateStatus.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnUpdateStatus.Enabled = false;
            this.btnUpdateStatus.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnUpdateStatus.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnUpdateStatus.Location = new System.Drawing.Point(70, 8);
            this.btnUpdateStatus.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnUpdateStatus.Name = "btnUpdateStatus";
            this.btnUpdateStatus.Size = new System.Drawing.Size(108, 30);
            this.btnUpdateStatus.TabIndex = 1;
            this.btnUpdateStatus.Text = "Update Status";
            this.btnUpdateStatus.UseVisualStyleBackColor = false;
            this.btnUpdateStatus.Click += new System.EventHandler(this.btnUpdateStatus_Click);

            this.btnAddService.BackColor = System.Drawing.Color.White;
            this.btnAddService.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddService.Enabled = false;
            this.btnAddService.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnAddService.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddService.Location = new System.Drawing.Point(184, 8);
            this.btnAddService.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnAddService.Name = "btnAddService";
            this.btnAddService.Size = new System.Drawing.Size(98, 30);
            this.btnAddService.TabIndex = 2;
            this.btnAddService.Text = "Add Service";
            this.btnAddService.UseVisualStyleBackColor = false;
            this.btnAddService.Click += new System.EventHandler(this.btnAddService_Click);

            this.btnAssignMechanic.BackColor = System.Drawing.Color.White;
            this.btnAssignMechanic.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAssignMechanic.Enabled = false;
            this.btnAssignMechanic.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnAssignMechanic.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAssignMechanic.Location = new System.Drawing.Point(288, 8);
            this.btnAssignMechanic.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnAssignMechanic.Name = "btnAssignMechanic";
            this.btnAssignMechanic.Size = new System.Drawing.Size(120, 30);
            this.btnAssignMechanic.TabIndex = 3;
            this.btnAssignMechanic.Text = "Assign Mechanic";
            this.btnAssignMechanic.UseVisualStyleBackColor = false;
            this.btnAssignMechanic.Click += new System.EventHandler(this.btnAssignMechanic_Click);

            this.btnApplyDiscount.BackColor = System.Drawing.Color.White;
            this.btnApplyDiscount.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnApplyDiscount.Enabled = false;
            this.btnApplyDiscount.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnApplyDiscount.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnApplyDiscount.ForeColor = System.Drawing.Color.FromArgb(46, 158, 107);
            this.btnApplyDiscount.Location = new System.Drawing.Point(414, 8);
            this.btnApplyDiscount.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnApplyDiscount.Name = "btnApplyDiscount";
            this.btnApplyDiscount.Size = new System.Drawing.Size(116, 30);
            this.btnApplyDiscount.TabIndex = 4;
            this.btnApplyDiscount.Text = "Apply Discount";
            this.btnApplyDiscount.UseVisualStyleBackColor = false;
            this.btnApplyDiscount.Click += new System.EventHandler(this.btnApplyDiscount_Click);

            this.btnDeactivate.BackColor = System.Drawing.Color.White;
            this.btnDeactivate.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDeactivate.Enabled = false;
            this.btnDeactivate.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnDeactivate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeactivate.ForeColor = System.Drawing.Color.FromArgb(217, 79, 79);
            this.btnDeactivate.Location = new System.Drawing.Point(536, 8);
            this.btnDeactivate.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDeactivate.Name = "btnDeactivate";
            this.btnDeactivate.Size = new System.Drawing.Size(88, 30);
            this.btnDeactivate.TabIndex = 5;
            this.btnDeactivate.Text = "Archive";
            this.btnDeactivate.UseVisualStyleBackColor = false;
            this.btnDeactivate.Click += new System.EventHandler(this.btnDeactivate_Click);

            this.btnRestore.BackColor = System.Drawing.Color.White;
            this.btnRestore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRestore.Enabled = false;
            this.btnRestore.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRestore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRestore.ForeColor = System.Drawing.Color.FromArgb(46, 158, 107);
            this.btnRestore.Location = new System.Drawing.Point(630, 8);
            this.btnRestore.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(74, 30);
            this.btnRestore.TabIndex = 6;
            this.btnRestore.Text = "Restore";
            this.btnRestore.UseVisualStyleBackColor = false;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);

            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(224, 230, 237);
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Location = new System.Drawing.Point(710, 8);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(74, 30);
            this.btnRefresh.TabIndex = 7;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            this.dgvRepairJobs.AllowUserToAddRows = false;
            this.dgvRepairJobs.AllowUserToDeleteRows = false;
            this.dgvRepairJobs.AutoGenerateColumns = false;
            this.dgvRepairJobs.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvRepairJobs.BackgroundColor = System.Drawing.Color.White;
            this.dgvRepairJobs.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvRepairJobs.ColumnHeadersHeight = 36;
            this.dgvRepairJobs.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
            {
                this.colId, this.colJobNo, this.colCustomer, this.colPlate, this.colMechanic, this.colPerf, this.colTotal, this.colStatus, this.colRemarks
            });
            this.dgvRepairJobs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvRepairJobs.Location = new System.Drawing.Point(24, 206);
            this.dgvRepairJobs.MultiSelect = false;
            this.dgvRepairJobs.Name = "dgvRepairJobs";
            this.dgvRepairJobs.ReadOnly = true;
            this.dgvRepairJobs.RowHeadersVisible = false;
            this.dgvRepairJobs.RowTemplate.Height = 34;
            this.dgvRepairJobs.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRepairJobs.Size = new System.Drawing.Size(952, 386);
            this.dgvRepairJobs.TabIndex = 4;
            this.dgvRepairJobs.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvRepairJobs_CellFormatting);
            this.dgvRepairJobs.SelectionChanged += new System.EventHandler(this.dgvRepairJobs_SelectionChanged);

            this.colId.DataPropertyName = "Id"; this.colId.FillWeight = 32F; this.colId.HeaderText = "ID"; this.colId.Name = "colId"; this.colId.ReadOnly = true;
            this.colJobNo.DataPropertyName = "JobNumber"; this.colJobNo.FillWeight = 105F; this.colJobNo.HeaderText = "Job No."; this.colJobNo.Name = "colJobNo"; this.colJobNo.ReadOnly = true;
            this.colCustomer.DataPropertyName = "CustomerName"; this.colCustomer.FillWeight = 110F; this.colCustomer.HeaderText = "Customer"; this.colCustomer.Name = "colCustomer"; this.colCustomer.ReadOnly = true;
            this.colPlate.DataPropertyName = "PlateNumber"; this.colPlate.FillWeight = 78F; this.colPlate.HeaderText = "Plate"; this.colPlate.Name = "colPlate"; this.colPlate.ReadOnly = true;
            this.colMechanic.DataPropertyName = "AssignedMechanicName"; this.colMechanic.FillWeight = 100F; this.colMechanic.HeaderText = "Mechanic"; this.colMechanic.Name = "colMechanic"; this.colMechanic.ReadOnly = true;
            this.colPerf.DataPropertyName = "AssignedMechanicPerformance"; this.colPerf.FillWeight = 135F; this.colPerf.HeaderText = "Performance"; this.colPerf.Name = "colPerf"; this.colPerf.ReadOnly = true;
            this.colTotal.DataPropertyName = "TotalCost"; this.colTotal.FillWeight = 70F; this.colTotal.HeaderText = "Total"; this.colTotal.Name = "colTotal"; this.colTotal.ReadOnly = true;
            this.colStatus.DataPropertyName = "StatusDisplay"; this.colStatus.FillWeight = 85F; this.colStatus.HeaderText = "Status"; this.colStatus.Name = "colStatus"; this.colStatus.ReadOnly = true;
            this.colRemarks.DataPropertyName = "RemarksDisplay"; this.colRemarks.FillWeight = 130F; this.colRemarks.HeaderText = "Remarks"; this.colRemarks.Name = "colRemarks"; this.colRemarks.ReadOnly = true;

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

            this.tabControl.Controls.Add(this.tabRepairJobs);
            this.tabControl.Controls.Add(this.tabMechanicPerf);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.TabIndex = 2;
            this.tabControl.SelectedIndexChanged += new System.EventHandler(this.tabControl_SelectedIndexChanged);

            this.tabRepairJobs.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.tabRepairJobs.Controls.Add(this.dgvRepairJobs);
            this.tabRepairJobs.Controls.Add(this.flpActions);
            this.tabRepairJobs.Controls.Add(this.pnlToolbar);
            this.tabRepairJobs.Controls.Add(this.pnlPagination);
            this.tabRepairJobs.Name = "tabRepairJobs";
            this.tabRepairJobs.Padding = new System.Windows.Forms.Padding(6);
            this.tabRepairJobs.Text = "Repair Jobs";

            this.tabMechanicPerf.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.tabMechanicPerf.Controls.Add(this.dgvMechanicPerf);
            this.tabMechanicPerf.Controls.Add(this.pnlMechChartHost);
            this.tabMechanicPerf.Controls.Add(this.pnlMechToolbar);
            this.tabMechanicPerf.Name = "tabMechanicPerf";
            this.tabMechanicPerf.Padding = new System.Windows.Forms.Padding(6);
            this.tabMechanicPerf.Text = "Mechanic Performance";

            this.pnlMechToolbar.BackColor = System.Drawing.Color.White;
            this.pnlMechToolbar.Controls.Add(this.btnRefreshMech);
            this.pnlMechToolbar.Controls.Add(this.lblMechSummary);
            this.pnlMechToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlMechToolbar.Height = 46;
            this.pnlMechToolbar.Name = "pnlMechToolbar";
            this.pnlMechToolbar.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);

            this.lblMechSummary.AutoSize = true;
            this.lblMechSummary.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblMechSummary.ForeColor = System.Drawing.Color.FromArgb(20, 27, 43);
            this.lblMechSummary.Location = new System.Drawing.Point(12, 14);
            this.lblMechSummary.Name = "lblMechSummary";
            this.lblMechSummary.Text = "Mechanic Workload, Completion Rates & Ratings";

            this.btnRefreshMech.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRefreshMech.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefreshMech.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefreshMech.Location = new System.Drawing.Point(842, 8);
            this.btnRefreshMech.Name = "btnRefreshMech";
            this.btnRefreshMech.Size = new System.Drawing.Size(92, 30);
            this.btnRefreshMech.Text = "Refresh";
            this.btnRefreshMech.Click += new System.EventHandler(this.btnRefreshMech_Click);

            this.pnlMechChartHost.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.pnlMechChartHost.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlMechChartHost.Height = 250;
            this.pnlMechChartHost.Name = "pnlMechChartHost";
            this.pnlMechChartHost.Padding = new System.Windows.Forms.Padding(0, 8, 0, 8);

            this.dgvMechanicPerf.AllowUserToAddRows = false;
            this.dgvMechanicPerf.AllowUserToDeleteRows = false;
            this.dgvMechanicPerf.AutoGenerateColumns = false;
            this.dgvMechanicPerf.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvMechanicPerf.BackgroundColor = System.Drawing.Color.White;
            this.dgvMechanicPerf.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvMechanicPerf.ColumnHeadersHeight = 36;
            this.dgvMechanicPerf.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colMechName,
            this.colMechBranch,
            this.colMechActive,
            this.colMechCompleted,
            this.colMechRate,
            this.colMechRating,
            this.colMechPerf,
            this.colMechAvail});
            this.dgvMechanicPerf.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMechanicPerf.MultiSelect = false;
            this.dgvMechanicPerf.Name = "dgvMechanicPerf";
            this.dgvMechanicPerf.ReadOnly = true;
            this.dgvMechanicPerf.RowHeadersVisible = false;
            this.dgvMechanicPerf.RowTemplate.Height = 36;
            this.dgvMechanicPerf.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvMechanicPerf.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvMechanicPerf_CellFormatting);

            this.colMechName.DataPropertyName = "FullName";
            this.colMechName.FillWeight = 135F;
            this.colMechName.HeaderText = "Mechanic";
            this.colMechName.Name = "colMechName";

            this.colMechBranch.DataPropertyName = "BranchName";
            this.colMechBranch.FillWeight = 105F;
            this.colMechBranch.HeaderText = "Branch";
            this.colMechBranch.Name = "colMechBranch";

            this.colMechActive.DataPropertyName = "ActiveAssignedJobs";
            this.colMechActive.FillWeight = 55F;
            this.colMechActive.HeaderText = "Active";
            this.colMechActive.Name = "colMechActive";

            this.colMechCompleted.DataPropertyName = "CompletedJobs";
            this.colMechCompleted.FillWeight = 70F;
            this.colMechCompleted.HeaderText = "Completed";
            this.colMechCompleted.Name = "colMechCompleted";

            this.colMechRate.DataPropertyName = "CompletionRateDisplay";
            this.colMechRate.FillWeight = 65F;
            this.colMechRate.HeaderText = "Rate";
            this.colMechRate.Name = "colMechRate";

            this.colMechRating.DataPropertyName = "RatingDisplay";
            this.colMechRating.FillWeight = 72F;
            this.colMechRating.HeaderText = "Rating";
            this.colMechRating.Name = "colMechRating";

            this.colMechPerf.DataPropertyName = "PerformanceIndicator";
            this.colMechPerf.FillWeight = 140F;
            this.colMechPerf.HeaderText = "Performance";
            this.colMechPerf.Name = "colMechPerf";

            this.colMechAvail.DataPropertyName = "Availability";
            this.colMechAvail.FillWeight = 80F;
            this.colMechAvail.HeaderText = "Availability";
            this.colMechAvail.Name = "colMechAvail";

            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.Name = "RepairJobsPage";
            this.Padding = new System.Windows.Forms.Padding(24, 18, 24, 18);
            this.Size = new System.Drawing.Size(1000, 656);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.flpActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRepairJobs)).EndInit();
            this.pnlPagination.ResumeLayout(false);
            this.flpPager.ResumeLayout(false);
            this.flpPager.PerformLayout();
            this.tabControl.ResumeLayout(false);
            this.tabRepairJobs.ResumeLayout(false);
            this.tabMechanicPerf.ResumeLayout(false);
            this.pnlMechToolbar.ResumeLayout(false);
            this.pnlMechToolbar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMechanicPerf)).EndInit();
            this.ResumeLayout(false);
        }
    }
}
