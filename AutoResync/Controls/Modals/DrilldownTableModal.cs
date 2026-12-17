using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.Themes;

namespace AutoResync.Controls.Modals
{
    /// <summary>
    /// Reusable paginated BI breakdown dialog built on BaseDialog.
    /// Includes empty-state display, consistent table styling, and double-click row inspection.
    /// </summary>
    public sealed class DrilldownTableModal : BaseDialog
    {
        private const int PageSize = 10;
        private readonly string[] _headers;
        private readonly List<PlatformKpiDetailRowDto> _allRows;
        private readonly DataGridView _grid;
        private readonly Label _lblEmpty;
        private readonly Label _lblCount;
        private readonly Label _lblPageInfo;
        private readonly Button _btnPrev;
        private readonly Button _btnNext;

        private int _currentPage = 1;
        private int _totalPages = 1;

        public DrilldownTableModal(string title, string[] headers, List<PlatformKpiDetailRowDto> rows)
            : base(title, "Close", "Double-click any row to view its complete details.", 840, 540)
        {
            _headers = headers != null && headers.Length >= 4
                ? headers
                : new[] { "Item", "Category", "Value", "Details" };
            _allRows = rows ?? new List<PlatformKpiDetailRowDto>();
            _totalPages = Math.Max(1, (int)Math.Ceiling(_allRows.Count / (double)PageSize));

            CancelDialogButton.Visible = false;

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[0], DataPropertyName = "Col1" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[1], DataPropertyName = "Col2" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[2], DataPropertyName = "Col3" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[3], DataPropertyName = "Col4" });
            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) OpenSelectedRowDetail();
            };
            ThemeManager.StyleDataGridView(_grid);

            _lblEmpty = new Label
            {
                Text = "No records found for this breakdown.",
                Font = Theme.DialogInputFont,
                ForeColor = Theme.DialogTextSecondary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };

            var pager = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = Theme.DialogBodyBg,
                Padding = new Padding(0, 8, 0, 0)
            };

            _lblCount = new Label
            {
                Dock = DockStyle.Left,
                Width = 240,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var pagerFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            _btnPrev = CreateDialogButton("Previous", isPrimary: false, isDestructive: false);
            _btnPrev.Height = 30;
            _btnPrev.Width = 86;
            _btnPrev.Click += (s, e) =>
            {
                if (_currentPage > 1) { _currentPage--; BindPage(); }
            };

            _lblPageInfo = new Label
            {
                AutoSize = true,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextPrimary,
                Margin = new Padding(10, 7, 10, 0)
            };

            _btnNext = CreateDialogButton("Next", isPrimary: false, isDestructive: false);
            _btnNext.Height = 30;
            _btnNext.Width = 76;
            _btnNext.Click += (s, e) =>
            {
                if (_currentPage < _totalPages) { _currentPage++; BindPage(); }
            };

            pagerFlow.Controls.Add(_btnPrev);
            pagerFlow.Controls.Add(_lblPageInfo);
            pagerFlow.Controls.Add(_btnNext);

            pager.Controls.Add(pagerFlow);
            pager.Controls.Add(_lblCount);

            BodyPanel.AutoScroll = false;
            BodyPanel.Controls.Add(_grid);
            BodyPanel.Controls.Add(_lblEmpty);
            BodyPanel.Controls.Add(pager);

            BindPage();
        }

        protected override Task<bool> OnSubmitAsync()
        {
            return Task.FromResult(true);
        }

        private void BindPage()
        {
            bool hasRows = _allRows.Count > 0;
            _grid.Visible = hasRows;
            _lblEmpty.Visible = !hasRows;

            List<PlatformKpiDetailRowDto> pageItems = _allRows
                .Skip((_currentPage - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            _grid.DataSource = null;
            _grid.DataSource = pageItems;

            int start = _allRows.Count == 0 ? 0 : ((_currentPage - 1) * PageSize) + 1;
            int end = Math.Min(_currentPage * PageSize, _allRows.Count);
            _lblCount.Text = string.Format("Showing {0}-{1} of {2}", start, end, _allRows.Count);
            _lblPageInfo.Text = string.Format("Page {0} of {1}", _currentPage, _totalPages);
            _btnPrev.Enabled = _currentPage > 1;
            _btnNext.Enabled = _currentPage < _totalPages;
        }

        private void OpenSelectedRowDetail()
        {
            if (_grid.SelectedRows.Count == 0) return;
            var row = _grid.SelectedRows[0].DataBoundItem as PlatformKpiDetailRowDto;
            if (row == null) return;

            using (var detailDlg = new BaseDialog("Record Details", "Close", row.Col1 ?? "Item", 480, 380))
            {
                var table = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    ColumnCount = 1,
                    BackColor = Color.Transparent
                };
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

                string[] vals = { row.Col1, row.Col2, row.Col3, row.Col4 };
                int r = 0;
                for (int i = 0; i < 4; i++)
                {
                    table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    table.Controls.Add(new Label
                    {
                        Text = _headers[i],
                        Font = Theme.DialogHelperFont,
                        ForeColor = Theme.DialogTextSecondary,
                        AutoSize = true,
                        Margin = new Padding(0, 6, 0, 2)
                    }, 0, r++);

                    table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    table.Controls.Add(new Label
                    {
                        Text = string.IsNullOrWhiteSpace(vals[i]) ? "-" : vals[i],
                        Font = Theme.DialogLabelFont,
                        ForeColor = Theme.DialogTextPrimary,
                        AutoSize = true,
                        MaximumSize = new Size(410, 0),
                        Margin = new Padding(0, 0, 0, 8)
                    }, 0, r++);
                }

                detailDlg.AddContent(table);
                detailDlg.ShowDialog(this);
            }
        }
    }
}
