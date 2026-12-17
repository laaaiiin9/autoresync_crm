using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Controls.Modals;
using AutoResync.DTOs.Platform;
using AutoResync.Helpers.Dialogs;
using AutoResync.Themes;

namespace AutoResync.Controls.Tables
{
    /// <summary>
    /// Reusable page-based CRUD foundation with search, filters, Show Archived toggle,
    /// Clear Filters, styled DataGridView, Edit/SoftDelete/Restore actions, and pagination.
    /// </summary>
    public abstract class CrudPageBase<TItem> : BaseModulePage where TItem : class
    {
        protected readonly Action<string, ToastLevel> Notify;

        protected TextBox SearchTextBox { get; private set; }
        protected CheckBox ShowArchivedCheckBox { get; private set; }
        protected ComboBox RecordStatusFilterComboBox { get; private set; }
        protected FlowLayoutPanel FiltersFlowPanel { get; private set; }
        protected FlowLayoutPanel ExtraFiltersFlowPanel { get; private set; }
        protected FlowLayoutPanel RowActionsFlowPanel { get; private set; }
        protected Button AddButton { get; private set; }
        protected Button EditButton { get; private set; }
        protected Button SoftDeleteButton { get; private set; }
        protected Button RestoreButton { get; private set; }
        protected DataGridView Grid { get; private set; }

        private Label _lblCount;
        private Label _lblPageInfo;
        private Button _btnPrev;
        private Button _btnNext;

        private readonly string _entitySingular;
        private readonly string _preservationNote;
        private List<TItem> _currentItems = new List<TItem>();

        protected int CurrentPage { get; set; } = 1;
        protected int PageSize { get; set; } = 10;
        protected int TotalCount { get; private set; }
        protected int TotalPages { get; private set; }

        protected string SearchText
        {
            get { return (SearchTextBox.Text ?? string.Empty).Trim(); }
        }

        protected bool IncludeArchived
        {
            get { return RecordStatusFilterComboBox != null && RecordStatusFilterComboBox.SelectedIndex > 0; }
        }

        protected bool ShowArchivedOnly
        {
            get { return RecordStatusFilterComboBox != null && RecordStatusFilterComboBox.SelectedIndex == 1; }
        }

        protected TItem SelectedItem
        {
            get
            {
                if (Grid.SelectedRows.Count == 0)
                {
                    return null;
                }

                int index = Grid.SelectedRows[0].Index;
                if (index < 0 || index >= _currentItems.Count)
                {
                    return null;
                }

                return _currentItems[index];
            }
        }

        protected CrudPageBase(
            string title,
            string subtitle,
            string entitySingular,
            string preservationNote,
            Action<string, ToastLevel> notify)
            : base(title, subtitle)
        {
            _entitySingular = entitySingular;
            _preservationNote = preservationNote;
            Notify = notify;

            BuildCrudLayout();
            ConfigureGridColumns(Grid);
            UpdateActionButtons();
        }

        private void BuildCrudLayout()
        {
            // 1. Top Search, Show Archived & Add Toolbar (Row 1 - never clipped)
            var toolbarPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = AppTheme.Surface,
                Padding = new Padding(12, 8, 12, 8)
            };
            toolbarPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, toolbarPanel.Width - 1, toolbarPanel.Height - 1);
                }
            };

            AddButton = new Button
            {
                Text = "+ Add " + _entitySingular,
                Dock = DockStyle.Right,
                Width = 148,
                Height = 34,
                BackColor = AppTheme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = AppTheme.ButtonFont,
                Cursor = Cursors.Hand
            };
            AddButton.FlatAppearance.BorderSize = 0;
            AddButton.FlatAppearance.MouseOverBackColor = AppTheme.PrimaryHover;
            AddButton.Click += async (s, e) => await HandleAddAsync();

            FiltersFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = AppTheme.Surface,
                Padding = new Padding(0, 2, 0, 0)
            };

            // 1b. Module-specific Filters Bar (Row 2 - auto-shown when AddFilterControl is used)
            ExtraFiltersFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                Visible = false,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = AppTheme.Surface,
                Padding = new Padding(12, 6, 12, 6)
            };
            ExtraFiltersFlowPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, ExtraFiltersFlowPanel.Height - 1, ExtraFiltersFlowPanel.Width, ExtraFiltersFlowPanel.Height - 1);
                }
            };

            SearchTextBox = new TextBox
            {
                Width = 220,
                Height = 28,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 3, 8, 0)
            };
            SearchTextBox.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    CurrentPage = 1;
                    await RefreshDataAsync();
                }
            };

            var btnSearch = CreateSecondaryButton("Search", 72);
            btnSearch.Click += async (s, e) =>
            {
                CurrentPage = 1;
                await RefreshDataAsync();
            };

            // Hidden compatibility proxy so existing pages toggling ShowArchivedCheckBox.Visible
            // automatically toggle the RecordStatusFilterComboBox dropdown.
            ShowArchivedCheckBox = new CheckBox { Visible = false };
            ShowArchivedCheckBox.VisibleChanged += (s, e) =>
            {
                if (RecordStatusFilterComboBox != null)
                {
                    RecordStatusFilterComboBox.Visible = ShowArchivedCheckBox.Visible;
                }
            };

            RecordStatusFilterComboBox = new ComboBox
            {
                Width = 132,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(4, 3, 8, 0)
            };
            RecordStatusFilterComboBox.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
            RecordStatusFilterComboBox.SelectedIndex = 0;
            RecordStatusFilterComboBox.SelectedIndexChanged += async (s, e) =>
            {
                CurrentPage = 1;
                await RefreshDataAsync();
            };

            FiltersFlowPanel.Controls.Add(SearchTextBox);
            FiltersFlowPanel.Controls.Add(btnSearch);
            FiltersFlowPanel.Controls.Add(RecordStatusFilterComboBox);

            toolbarPanel.Controls.Add(FiltersFlowPanel);
            toolbarPanel.Controls.Add(AddButton);

            // 2. Row Actions Bar
            var actionsBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = AppTheme.Background,
                Padding = new Padding(0, 8, 0, 4)
            };

            RowActionsFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = AppTheme.Background
            };

            EditButton = CreateSecondaryButton("Edit", 78);
            EditButton.Click += async (s, e) => await HandleEditAsync();

            SoftDeleteButton = CreateSecondaryButton("Deactivate", 96);
            SoftDeleteButton.ForeColor = AppTheme.Danger;
            SoftDeleteButton.Click += async (s, e) => await HandleSoftDeleteAsync();

            RestoreButton = CreateSecondaryButton("Restore", 84);
            RestoreButton.ForeColor = AppTheme.Success;
            RestoreButton.Click += async (s, e) => await HandleRestoreAsync();

            var btnRefresh = CreateSecondaryButton("Refresh", 82);
            btnRefresh.Click += async (s, e) => await RefreshDataAsync();

            RowActionsFlowPanel.Controls.Add(EditButton);
            RowActionsFlowPanel.Controls.Add(SoftDeleteButton);
            RowActionsFlowPanel.Controls.Add(RestoreButton);
            RowActionsFlowPanel.Controls.Add(btnRefresh);
            actionsBar.Controls.Add(RowActionsFlowPanel);

            // 3. Pagination Footer
            var paginationPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 8, 14, 8)
            };
            paginationPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, paginationPanel.Width - 1, paginationPanel.Height - 1);
                }
            };

            _lblCount = new Label
            {
                Text = "Showing 0 of 0",
                ForeColor = AppTheme.SecondaryText,
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 240,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var pageControls = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                BackColor = AppTheme.Surface
            };

            _btnPrev = CreateSecondaryButton("Previous", 80);
            _btnPrev.Click += async (s, e) =>
            {
                if (CurrentPage > 1)
                {
                    CurrentPage--;
                    await RefreshDataAsync();
                }
            };

            _lblPageInfo = new Label
            {
                Text = "Page 1 of 1",
                ForeColor = AppTheme.MainText,
                AutoSize = true,
                Margin = new Padding(8, 6, 8, 0)
            };

            _btnNext = CreateSecondaryButton("Next", 72);
            _btnNext.Click += async (s, e) =>
            {
                if (CurrentPage < TotalPages)
                {
                    CurrentPage++;
                    await RefreshDataAsync();
                }
            };

            pageControls.Controls.Add(_btnPrev);
            pageControls.Controls.Add(_lblPageInfo);
            pageControls.Controls.Add(_btnNext);

            paginationPanel.Controls.Add(_lblCount);
            paginationPanel.Controls.Add(pageControls);

            // 4. Styled DataGridView
            Grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = AppTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = AppTheme.Border,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 36 },
                ColumnHeadersHeight = 40,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };

            Grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = AppTheme.Background,
                ForeColor = AppTheme.SecondaryText,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Padding = new Padding(8, 0, 8, 0)
            };

            Grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.MainText,
                SelectionBackColor = Color.FromArgb(232, 241, 252),
                SelectionForeColor = AppTheme.MainText,
                Padding = new Padding(8, 0, 8, 0)
            };

            Grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(250, 251, 253),
                ForeColor = AppTheme.MainText,
                SelectionBackColor = Color.FromArgb(232, 241, 252),
                SelectionForeColor = AppTheme.MainText,
                Padding = new Padding(8, 0, 8, 0)
            };

            // Enable double-buffering on DataGridView to prevent scrolling flicker
            typeof(DataGridView).InvokeMember(
                "DoubleBuffered",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
                null,
                Grid,
                new object[] { true });

            Grid.SelectionChanged += (s, e) => UpdateActionButtons();
            Grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= _currentItems.Count) return;

                // Global Month-Day-Year date display across all tables
                if (e.Value is DateTime dt)
                {
                    e.Value = dt.ToLocalTime().ToString("MM-dd-yyyy");
                    e.FormattingApplied = true;
                }

                TItem rowItem = _currentItems[e.RowIndex];
                if (rowItem != null && IsRowArchived(rowItem))
                {
                    e.CellStyle.BackColor = Color.FromArgb(253, 242, 242);
                    e.CellStyle.ForeColor = AppTheme.Danger;
                    if (Grid.Columns[e.ColumnIndex].HeaderText == "Status")
                    {
                        e.Value = "Archived";
                        e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                        e.FormattingApplied = true;
                    }
                }
            };
            Grid.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex >= 0 && SelectedItem != null && !IsRowArchived(SelectedItem))
                {
                    await HandleEditAsync();
                }
            };

            BodyPanel.Controls.Add(Grid);
            BodyPanel.Controls.Add(paginationPanel);
            BodyPanel.Controls.Add(actionsBar);
            BodyPanel.Controls.Add(ExtraFiltersFlowPanel);
            BodyPanel.Controls.Add(toolbarPanel);
        }

        protected void AddFilterControl(Control control)
        {
            control.Margin = new Padding(0, 2, 8, 2);
            ExtraFiltersFlowPanel.Controls.Add(control);
            ExtraFiltersFlowPanel.Visible = true;
        }

        protected Button CreateSecondaryButton(string text, int width)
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

        protected override async Task LoadDataAsync()
        {
            PagedResultDto<TItem> page = await FetchPageAsync(CurrentPage, PageSize, SearchText, IncludeArchived);
            List<TItem> fetched = page != null && page.Items != null ? page.Items : new List<TItem>();
            if (ShowArchivedOnly)
            {
                _currentItems = fetched.FindAll(IsRowArchived);
                TotalCount = _currentItems.Count;
            }
            else
            {
                _currentItems = fetched;
                TotalCount = page != null ? page.TotalCount : 0;
            }
            TotalPages = page != null && page.TotalPages > 0 ? page.TotalPages : 1;

            Grid.DataSource = null;
            Grid.DataSource = _currentItems;

            int start = TotalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
            int end = Math.Min(CurrentPage * PageSize, TotalCount);
            _lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, TotalCount);
            _lblPageInfo.Text = string.Format("Page {0} of {1}", CurrentPage, TotalPages);
            _btnPrev.Enabled = CurrentPage > 1;
            _btnNext.Enabled = CurrentPage < TotalPages;

            UpdateActionButtons();
        }

        protected virtual void UpdateActionButtons()
        {
            TItem item = SelectedItem;
            bool hasSelection = item != null;
            bool isArchived = hasSelection && IsRowArchived(item);

            EditButton.Enabled = hasSelection && !isArchived;
            SoftDeleteButton.Enabled = hasSelection && !isArchived;
            RestoreButton.Enabled = hasSelection && isArchived;
        }

        private async Task HandleAddAsync()
        {
            bool changed = await OnAddClickedAsync();
            if (changed)
            {
                Notify?.Invoke(_entitySingular + " created successfully.", ToastLevel.Success);
                CurrentPage = 1;
                await RefreshDataAsync();
            }
        }

        private async Task HandleEditAsync()
        {
            TItem item = SelectedItem;
            if (item == null)
            {
                return;
            }

            bool changed = await OnEditClickedAsync(item);
            if (changed)
            {
                Notify?.Invoke(_entitySingular + " updated successfully.", ToastLevel.Success);
                await RefreshDataAsync();
            }
        }

        private async Task HandleSoftDeleteAsync()
        {
            TItem item = SelectedItem;
            if (item == null)
            {
                return;
            }

            using (var confirm = new SoftDeleteConfirmDialog(_entitySingular, GetRowDisplayName(item), _preservationNote))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }
            }

            try
            {
                await OnSoftDeleteConfirmedAsync(item);
                Notify?.Invoke(_entitySingular + " moved to archived records.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                Notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        private async Task HandleRestoreAsync()
        {
            TItem item = SelectedItem;
            if (item == null)
            {
                return;
            }

            try
            {
                await OnRestoreClickedAsync(item);
                Notify?.Invoke(_entitySingular + " restored successfully.", ToastLevel.Success);
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                Notify?.Invoke(ex.Message, ToastLevel.Error);
            }
        }

        protected abstract void ConfigureGridColumns(DataGridView grid);
        protected abstract Task<PagedResultDto<TItem>> FetchPageAsync(int pageNumber, int pageSize, string search, bool includeArchived);
        protected abstract Task<bool> OnAddClickedAsync();
        protected abstract Task<bool> OnEditClickedAsync(TItem item);
        protected abstract Task OnSoftDeleteConfirmedAsync(TItem item);
        protected abstract Task OnRestoreClickedAsync(TItem item);
        protected abstract bool IsRowArchived(TItem item);
        protected abstract string GetRowDisplayName(TItem item);
        protected virtual void OnClearFilters() { }
    }
}
