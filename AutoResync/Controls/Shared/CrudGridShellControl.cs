using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Shared
{
    public partial class CrudGridShellControl : UserControl
    {
        public event EventHandler SearchRequested;
        public event EventHandler RecordScopeChanged;
        public event EventHandler AddClicked;
        public event EventHandler EditClicked;
        public event EventHandler DeactivateClicked;
        public event EventHandler RestoreClicked;
        public event EventHandler RefreshClicked;
        public event EventHandler PreviousPageClicked;
        public event EventHandler NextPageClicked;
        public event EventHandler GridSelectionChanged;
        public event DataGridViewCellFormattingEventHandler GridCellFormatting;

        public CrudGridShellControl()
        {
            InitializeComponent();
            if (cboRecordScope.Items.Count > 0)
            {
                cboRecordScope.SelectedIndex = 0;
            }
        }

        [Category("AutoResync")]
        [DefaultValue("Module Title")]
        public string PageTitle
        {
            get { return lblTitle.Text; }
            set { lblTitle.Text = value ?? string.Empty; }
        }

        [Category("AutoResync")]
        [DefaultValue("Manage records.")]
        public string PageSubtitle
        {
            get { return lblSubtitle.Text; }
            set { lblSubtitle.Text = value ?? string.Empty; }
        }

        [Category("AutoResync")]
        [DefaultValue("+ Add")]
        public string AddButtonText
        {
            get { return btnAdd.Text; }
            set { btnAdd.Text = value ?? "+ Add"; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DataGridView Grid { get { return dgvItems; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FlowLayoutPanel ExtraFiltersPanel { get { return flpExtraFilters; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FlowLayoutPanel RowActionsPanel { get { return flpActions; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Button AddButton { get { return btnAdd; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Button EditButton { get { return btnEdit; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Button DeactivateButton { get { return btnDeactivate; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Button RestoreButton { get { return btnRestore; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ComboBox RecordScopeCombo { get { return cboRecordScope; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ComboBox RecordScopeComboBox { get { return cboRecordScope; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SearchText { get { return (txtSearch.Text ?? string.Empty).Trim(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IncludeArchived { get { return cboRecordScope.SelectedIndex != 0; } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowArchivedOnly { get { return cboRecordScope.SelectedIndex == 1; } }

        public void ShowError(string message)
        {
            lblError.Text = string.IsNullOrWhiteSpace(message) ? string.Empty : ("Error: " + message);
            lblError.Visible = !string.IsNullOrWhiteSpace(message);
        }

        public void UpdatePagination(int currentPage, int totalPages, int totalCount, int pageSize)
        {
            int start = totalCount == 0 ? 0 : ((currentPage - 1) * pageSize) + 1;
            int end = Math.Min(currentPage * pageSize, totalCount);
            lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, totalCount);
            lblPageInfo.Text = string.Format("Page {0} of {1}", currentPage, Math.Max(1, totalPages));
            btnPrev.Enabled = currentPage > 1;
            btnNext.Enabled = currentPage < totalPages;
        }

        public void AddFilterControl(Control control)
        {
            flpExtraFilters.Visible = true;
            control.Margin = new Padding(0, 3, 8, 3);
            flpExtraFilters.Controls.Add(control);
        }

        public Button CreateActionButton(string text, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.MainText,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            btn.FlatAppearance.BorderColor = AppTheme.Border;
            return btn;
        }

        public Button AddActionButton(string text, int width, Func<Task> onClick)
        {
            Button btn = CreateActionButton(text, width);
            if (onClick != null)
            {
                btn.Click += async (s, e) => await onClick();
            }
            flpActions.Controls.Add(btn);
            return btn;
        }

        private void btnSearch_Click(object sender, EventArgs e) { SearchRequested?.Invoke(this, EventArgs.Empty); }
        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        private void cboRecordScope_SelectedIndexChanged(object sender, EventArgs e) { RecordScopeChanged?.Invoke(this, EventArgs.Empty); }
        private void btnAdd_Click(object sender, EventArgs e) { AddClicked?.Invoke(this, EventArgs.Empty); }
        private void btnEdit_Click(object sender, EventArgs e) { EditClicked?.Invoke(this, EventArgs.Empty); }
        private void btnDeactivate_Click(object sender, EventArgs e) { DeactivateClicked?.Invoke(this, EventArgs.Empty); }
        private void btnRestore_Click(object sender, EventArgs e) { RestoreClicked?.Invoke(this, EventArgs.Empty); }
        private void btnRefresh_Click(object sender, EventArgs e) { RefreshClicked?.Invoke(this, EventArgs.Empty); }
        private void btnPrev_Click(object sender, EventArgs e) { PreviousPageClicked?.Invoke(this, EventArgs.Empty); }
        private void btnNext_Click(object sender, EventArgs e) { NextPageClicked?.Invoke(this, EventArgs.Empty); }
        private void dgvItems_SelectionChanged(object sender, EventArgs e) { GridSelectionChanged?.Invoke(this, EventArgs.Empty); }
        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is DateTime dt)
            {
                e.Value = dt == DateTime.MinValue ? string.Empty : dt.ToString("MMMM dd, yyyy");
                e.FormattingApplied = true;
            }
            GridCellFormatting?.Invoke(this, e);
        }
    }
}
