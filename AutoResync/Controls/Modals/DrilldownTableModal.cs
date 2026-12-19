using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Themes;

namespace AutoResync.Controls.Modals
{
    /// <summary>
    /// Interactive BI Insight, Explanation, and Contextual Action Modal built on BaseDialog.
    /// Keeps dashboard analytics interactions completely independent from CRUD row detail viewing.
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

        public DrilldownTableModal(
            string title,
            string[] headers,
            List<PlatformKpiDetailRowDto> rows,
            string summaryDescription = null,
            string whatItRepresents = null,
            List<string> observations = null,
            List<BiRecommendedActionDto> recommendations = null,
            Action<BiRecommendedActionDto> onRecommendationSelected = null,
            string selectedPointHighlight = null,
            Action onCreatePromotion = null,
            string createPromotionButtonText = null)
            : base(
                title,
                "Close",
                "Live Business Intelligence analysis, trends, and recommended contextual actions.",
                880,
                recommendations != null && recommendations.Count > 0 ? 680 : 600)
        {
            _headers = headers != null && headers.Length >= 4
                ? headers
                : new[] { "Category / Period", "Metric", "Value", "Comparison / Share" };
            _allRows = rows ?? new List<PlatformKpiDetailRowDto>();
            _totalPages = Math.Max(1, (int)Math.Ceiling(_allRows.Count / (double)PageSize));

            CancelDialogButton.Visible = false;

            if (onCreatePromotion != null)
            {
                string promoText = string.IsNullOrWhiteSpace(createPromotionButtonText)
                    ? "Create Promotion"
                    : createPromotionButtonText;
                var btnPromo = CreateDialogButton(promoText, isPrimary: true, isDestructive: false);
                btnPromo.Dock = DockStyle.Left;
                btnPromo.Width = Math.Max(160, TextRenderer.MeasureText(promoText, Theme.DialogButtonFont).Width + 32);
                btnPromo.Click += (s, e) =>
                {
                    AllowCloseWithoutPrompt();
                    DialogResult = DialogResult.OK;
                    Close();
                    onCreatePromotion();
                };
                FooterPanel.Controls.Add(btnPromo);
            }

            BodyPanel.AutoScroll = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0, 0, 6, 8)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            int rowIdx = 0;

            // 1. Selected Data Point Highlight (when user clicked a specific bar, slice, or point)
            if (!string.IsNullOrWhiteSpace(selectedPointHighlight))
            {
                var ptCard = CreateAccentCard(
                    "SELECTED DATA POINT",
                    selectedPointHighlight.Trim(),
                    null,
                    Color.FromArgb(239, 246, 255),
                    Color.FromArgb(191, 219, 254),
                    Theme.DialogPrimary);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(ptCard, 0, rowIdx++);
            }

            // 2. What This Metric / Chart Represents
            if (!string.IsNullOrWhiteSpace(whatItRepresents))
            {
                var repCard = CreateAccentCard(
                    "WHAT THIS DATA REPRESENTS",
                    whatItRepresents.Trim(),
                    null,
                    Color.FromArgb(248, 250, 252),
                    Color.FromArgb(226, 232, 240),
                    Theme.SlateBlue);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(repCard, 0, rowIdx++);
            }

            // 3. Current Analysis, Trends & Key Observations
            bool hasSummary = !string.IsNullOrWhiteSpace(summaryDescription);
            bool hasObs = observations != null && observations.Count > 0;
            if (hasSummary || hasObs)
            {
                var insightCard = CreateAccentCard(
                    "CURRENT HAPPENINGS, TRENDS & OBSERVATIONS",
                    hasSummary ? summaryDescription.Trim() : null,
                    observations,
                    Color.FromArgb(240, 249, 246),
                    Color.FromArgb(204, 229, 222),
                    Theme.TealDeep);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(insightCard, 0, rowIdx++);
            }

            // 4. Contextual Recommended Business Actions
            if (recommendations != null && recommendations.Count > 0 && onRecommendationSelected != null)
            {
                var recContainer = new Panel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    BackColor = Color.FromArgb(255, 251, 235),
                    Padding = new Padding(14, 12, 14, 12),
                    Margin = new Padding(0, 0, 0, 12)
                };
                recContainer.Paint += (s, e) =>
                {
                    using (var accent = new SolidBrush(Theme.Warning))
                        e.Graphics.FillRectangle(accent, 0, 0, 4, recContainer.Height);
                    using (var border = new Pen(Color.FromArgb(253, 230, 138), 1f))
                        e.Graphics.DrawRectangle(border, 0, 0, recContainer.Width - 1, recContainer.Height - 1);
                };

                var recStack = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 1,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0)
                };
                recStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

                int rRow = 0;
                recStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                recStack.Controls.Add(new Label
                {
                    Text = "RECOMMENDED CONTEXTUAL ACTIONS",
                    Font = Theme.CaptionBoldFont,
                    ForeColor = Color.FromArgb(180, 83, 9),
                    AutoSize = true,
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 0, 0, 6)
                }, 0, rRow++);

                foreach (BiRecommendedActionDto rec in recommendations)
                {
                    BiRecommendedActionDto captured = rec;
                    var itemGrid = new TableLayoutPanel
                    {
                        Dock = DockStyle.Top,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        ColumnCount = 2,
                        BackColor = Color.White,
                        Padding = new Padding(12, 8, 12, 8),
                        Margin = new Padding(0, 0, 0, 6)
                    };
                    itemGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                    itemGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                    itemGrid.Paint += (s, e) =>
                    {
                        using (var p = new Pen(Color.FromArgb(226, 232, 240)))
                            e.Graphics.DrawRectangle(p, 0, 0, itemGrid.Width - 1, itemGrid.Height - 1);
                    };

                    var textPanel = new FlowLayoutPanel
                    {
                        Dock = DockStyle.Fill,
                        FlowDirection = FlowDirection.TopDown,
                        WrapContents = false,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        BackColor = Color.Transparent,
                        Margin = new Padding(0, 0, 12, 0)
                    };
                    textPanel.Controls.Add(new Label
                    {
                        Text = string.IsNullOrWhiteSpace(rec.RecommendationTitle) ? rec.ButtonText : rec.RecommendationTitle,
                        Font = Theme.DialogLabelFont,
                        ForeColor = Theme.DialogTextPrimary,
                        AutoSize = true,
                        MaximumSize = new Size(510, 0),
                        Margin = new Padding(0, 0, 0, 2)
                    });
                    if (!string.IsNullOrWhiteSpace(rec.Rationale))
                    {
                        textPanel.Controls.Add(new Label
                        {
                            Text = rec.Rationale,
                            Font = Theme.DialogHelperFont,
                            ForeColor = Theme.DialogTextSecondary,
                            AutoSize = true,
                            MaximumSize = new Size(510, 0),
                            Margin = new Padding(0)
                        });
                    }

                    bool isPrimaryPromo = string.Equals(rec.ActionKey, "CreateLoyalty", StringComparison.OrdinalIgnoreCase) ||
                                          string.Equals(rec.ActionKey, "CreateDiscount", StringComparison.OrdinalIgnoreCase);
                    var actionBtn = CreateDialogButton(
                        string.IsNullOrWhiteSpace(rec.ButtonText) ? "Take Action" : rec.ButtonText,
                        isPrimary: isPrimaryPromo,
                        isDestructive: false);
                    actionBtn.AutoSize = false;
                    actionBtn.Width = Math.Max(186, TextRenderer.MeasureText(actionBtn.Text, Theme.DialogButtonFont).Width + 28);
                    actionBtn.Height = 34;
                    actionBtn.Anchor = AnchorStyles.Right;
                    actionBtn.Margin = new Padding(4, 4, 0, 4);
                    actionBtn.Click += (s, e) =>
                    {
                        AllowCloseWithoutPrompt();
                        DialogResult = DialogResult.OK;
                        Close();
                        onRecommendationSelected(captured);
                    };

                    itemGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    itemGrid.Controls.Add(textPanel, 0, 0);
                    itemGrid.Controls.Add(actionBtn, 1, 0);

                    recStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    recStack.Controls.Add(itemGrid, 0, rRow++);
                }

                recContainer.Controls.Add(recStack);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(recContainer, 0, rowIdx++);
            }

            // 5. Supporting Figures & Breakdown Table
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(new Label
            {
                Text = "SUPPORTING FIGURES & BREAKDOWN",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 6)
            }, 0, rowIdx++);

            var gridHost = new Panel
            {
                Dock = DockStyle.Top,
                Height = 250,
                BackColor = Color.White,
                Margin = new Padding(0)
            };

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
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Tag = "NoAutoRowModal"
            };
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[0], DataPropertyName = "Col1" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[1], DataPropertyName = "Col2" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[2], DataPropertyName = "Col3" });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _headers[3], DataPropertyName = "Col4" });
            ThemeManager.StyleDataGridView(_grid);

            _lblEmpty = new Label
            {
                Text = "No supporting records found for the selected timeframe.",
                Font = Theme.DialogInputFont,
                ForeColor = Theme.DialogTextSecondary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };

            gridHost.Controls.Add(_grid);
            gridHost.Controls.Add(_lblEmpty);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(gridHost, 0, rowIdx++);

            var pager = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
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

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(pager, 0, rowIdx++);

            BodyPanel.Controls.Add(root);
            BindPage();
        }

        private static Panel CreateAccentCard(
            string heading,
            string body,
            List<string> bullets,
            Color bg,
            Color borderColor,
            Color accentColor)
        {
            var card = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = bg,
                Padding = new Padding(14, 10, 14, 10),
                Margin = new Padding(0, 0, 0, 10)
            };
            card.Paint += (s, e) =>
            {
                using (var accent = new SolidBrush(accentColor))
                    e.Graphics.FillRectangle(accent, 0, 0, 4, card.Height);
                using (var border = new Pen(borderColor, 1f))
                    e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
            };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            int r = 0;

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(new Label
            {
                Text = heading,
                Font = Theme.CaptionBoldFont,
                ForeColor = accentColor,
                AutoSize = true,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 4)
            }, 0, r++);

            if (!string.IsNullOrWhiteSpace(body))
            {
                stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                stack.Controls.Add(new Label
                {
                    Text = body,
                    Font = Theme.DialogInputFont,
                    ForeColor = Theme.DialogTextPrimary,
                    AutoSize = true,
                    MaximumSize = new Size(775, 0),
                    BackColor = Color.Transparent,
                    Margin = new Padding(0, 0, 0, bullets != null && bullets.Count > 0 ? 6 : 0)
                }, 0, r++);
            }

            if (bullets != null)
            {
                foreach (string b in bullets)
                {
                    if (string.IsNullOrWhiteSpace(b)) continue;
                    stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    stack.Controls.Add(new Label
                    {
                        Text = "\u2022  " + b.Trim(),
                        Font = Theme.DialogHelperFont,
                        ForeColor = Theme.DialogTextPrimary,
                        AutoSize = true,
                        MaximumSize = new Size(775, 0),
                        BackColor = Color.Transparent,
                        Margin = new Padding(4, 1, 0, 2)
                    }, 0, r++);
                }
            }

            card.Controls.Add(stack);
            return card;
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
    }
}
