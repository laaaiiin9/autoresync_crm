using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Business-friendly BI Chart Breakdown Modal built on BaseDialog.
    /// Presents 4 concise sections (Summary, Key Figures, Key Insights, Recommended Actions)
    /// plus a collapsible Advanced Details section containing the full paginated data table.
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
                "Clear summary, key figures, insights, and recommended next steps.",
                860,
                680)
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
                Padding = new Padding(0, 0, 8, 10)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            int rowIdx = 0;

            // =========================================================
            // 1. SUMMARY (plain business language + selected data badge)
            // =========================================================
            string conciseSummary = !string.IsNullOrWhiteSpace(whatItRepresents)
                ? SimplifySentence(whatItRepresents)
                : (!string.IsNullOrWhiteSpace(summaryDescription) ? SimplifySentence(summaryDescription) : "Snapshot of key business performance figures for your selected period.");

            var summaryCard = BuildSummarySection(conciseSummary, selectedPointHighlight);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(summaryCard, 0, rowIdx++);

            // =========================================================
            // 2. KEY FIGURES (compact KPI cards computed from _allRows)
            // =========================================================
            var keyFiguresPanel = BuildKeyFiguresSection(_allRows, selectedPointHighlight, summaryDescription);
            if (keyFiguresPanel != null)
            {
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(keyFiguresPanel, 0, rowIdx++);
            }

            // =========================================================
            // 3. KEY INSIGHTS (short bulleted findings w/ visual icons)
            // =========================================================
            var insightItems = BuildConciseInsights(summaryDescription, observations);
            if (insightItems.Count > 0)
            {
                var insightsCard = BuildKeyInsightsSection(insightItems);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(insightsCard, 0, rowIdx++);
            }

            // =========================================================
            // 4. RECOMMENDED ACTIONS (practical next steps + buttons)
            // =========================================================
            if (recommendations != null && recommendations.Count > 0 && onRecommendationSelected != null)
            {
                var recContainer = BuildRecommendedActionsSection(recommendations, onRecommendationSelected);
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.Controls.Add(recContainer, 0, rowIdx++);
            }

            // =========================================================
            // 5. EXPANDABLE ADVANCED DETAILS (collapsed by default)
            // =========================================================
            var advancedToggle = new Button
            {
                Text = string.Format("\u25B8  Advanced Details  \u2014  View full breakdown table ({0} record{1}) & historical notes",
                    _allRows.Count, _allRows.Count == 1 ? string.Empty : "s"),
                Dock = DockStyle.Top,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Theme.Navy,
                Font = Theme.CaptionBoldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 12, 0),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 4, 0, 6)
            };
            advancedToggle.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

            var advancedHost = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 8),
                Margin = new Padding(0, 0, 0, 8),
                Visible = false
            };
            advancedHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            advancedHost.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240)))
                    e.Graphics.DrawRectangle(pen, 0, 0, advancedHost.Width - 1, advancedHost.Height - 1);
            };

            int aRow = 0;
            bool hasFullNotes = !string.IsNullOrWhiteSpace(summaryDescription) || (observations != null && observations.Count > 0);
            if (hasFullNotes)
            {
                var notesLines = new List<string>();
                if (!string.IsNullOrWhiteSpace(summaryDescription)) notesLines.Add(summaryDescription.Trim());
                if (observations != null)
                {
                    foreach (string o in observations)
                    {
                        if (!string.IsNullOrWhiteSpace(o)) notesLines.Add("\u2022 " + o.Trim());
                    }
                }
                advancedHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                advancedHost.Controls.Add(new Label
                {
                    Text = string.Join(Environment.NewLine, notesLines),
                    Font = Theme.DialogHelperFont,
                    ForeColor = Theme.DialogTextSecondary,
                    AutoSize = true,
                    MaximumSize = new Size(760, 0),
                    Margin = new Padding(0, 0, 0, 10)
                }, 0, aRow++);
            }

            var gridHost = new Panel
            {
                Dock = DockStyle.Top,
                Height = 230,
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
            advancedHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            advancedHost.Controls.Add(gridHost, 0, aRow++);

            var pager = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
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
            _btnPrev.Height = 28;
            _btnPrev.Width = 84;
            _btnPrev.Click += (s, e) =>
            {
                if (_currentPage > 1) { _currentPage--; BindPage(); }
            };

            _lblPageInfo = new Label
            {
                AutoSize = true,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextPrimary,
                Margin = new Padding(10, 6, 10, 0)
            };

            _btnNext = CreateDialogButton("Next", isPrimary: false, isDestructive: false);
            _btnNext.Height = 28;
            _btnNext.Width = 74;
            _btnNext.Click += (s, e) =>
            {
                if (_currentPage < _totalPages) { _currentPage++; BindPage(); }
            };

            pagerFlow.Controls.Add(_btnPrev);
            pagerFlow.Controls.Add(_lblPageInfo);
            pagerFlow.Controls.Add(_btnNext);
            pager.Controls.Add(pagerFlow);
            pager.Controls.Add(_lblCount);

            advancedHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            advancedHost.Controls.Add(pager, 0, aRow++);

            advancedToggle.Click += (s, e) =>
            {
                bool expand = !advancedHost.Visible;
                advancedHost.Visible = expand;
                advancedToggle.Text = expand
                    ? "\u25BE  Hide Advanced Details"
                    : string.Format("\u25B8  Advanced Details  \u2014  View full breakdown table ({0} record{1}) & historical notes",
                        _allRows.Count, _allRows.Count == 1 ? string.Empty : "s");
            };

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(advancedToggle, 0, rowIdx++);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(advancedHost, 0, rowIdx++);

            BodyPanel.Controls.Add(root);
            BindPage();
        }

        private static string SimplifySentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            string clean = text.Trim().Replace("\r", " ").Replace("\n", " ");
            if (clean.Length <= 210) return clean;
            int end = clean.IndexOf(". ", 90, StringComparison.Ordinal);
            return end > 0 ? clean.Substring(0, end + 1) : clean.Substring(0, 207) + "...";
        }

        private static Panel BuildSummarySection(string summaryText, string selectedPoint)
        {
            var card = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(14, 11, 14, 11),
                Margin = new Padding(0, 0, 0, 12)
            };
            card.Paint += (s, e) =>
            {
                using (var accent = new SolidBrush(Theme.SlateBlue))
                    e.Graphics.FillRectangle(accent, 0, 0, 4, card.Height);
                using (var border = new Pen(Color.FromArgb(226, 232, 240), 1f))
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
                Text = "1.  SUMMARY",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.SlateBlue,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            }, 0, r++);

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(new Label
            {
                Text = summaryText,
                Font = Theme.DialogInputFont,
                ForeColor = Theme.DialogTextPrimary,
                AutoSize = true,
                MaximumSize = new Size(765, 0),
                Margin = new Padding(0, 0, 0, string.IsNullOrWhiteSpace(selectedPoint) ? 0 : 8)
            }, 0, r++);

            if (!string.IsNullOrWhiteSpace(selectedPoint))
            {
                var badge = new Label
                {
                    Text = "  Selected: " + selectedPoint.Trim() + "  ",
                    Font = Theme.CaptionBoldFont,
                    ForeColor = Color.FromArgb(29, 78, 216),
                    BackColor = Color.FromArgb(219, 234, 254),
                    AutoSize = true,
                    Padding = new Padding(6, 4, 6, 4),
                    Margin = new Padding(0)
                };
                stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                stack.Controls.Add(badge, 0, r++);
            }

            card.Controls.Add(stack);
            return card;
        }

        private static Panel BuildKeyFiguresSection(
            List<PlatformKpiDetailRowDto> rows,
            string selectedPointHighlight,
            string summaryDescription)
        {
            var numericItems = new List<Tuple<string, decimal>>();
            foreach (var row in rows ?? new List<PlatformKpiDetailRowDto>())
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Col3)) continue;
                string cleaned = row.Col3.Replace("\u20B1", "").Replace(",", "").Replace("%", "").Trim();
                if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal val))
                {
                    numericItems.Add(Tuple.Create(row.Col1 ?? "-", val));
                }
            }

            if (numericItems.Count == 0) return null;

            bool isCurrency = rows.Any(r => (r.Col2 ?? "").IndexOf("Revenue", StringComparison.OrdinalIgnoreCase) >= 0
                || (r.Col2 ?? "").IndexOf("\u20B1", StringComparison.OrdinalIgnoreCase) >= 0
                || (r.Col3 ?? "").IndexOf("\u20B1", StringComparison.OrdinalIgnoreCase) >= 0);

            Func<decimal, string> fmt = v => isCurrency ? ("\u20B1" + v.ToString("N2")) : v.ToString("N0");

            decimal total = numericItems.Sum(x => x.Item2);
            decimal avg = numericItems.Average(x => x.Item2);
            var top = numericItems.OrderByDescending(x => x.Item2).First();
            var latest = numericItems.Last();

            bool declined = !string.IsNullOrWhiteSpace(summaryDescription)
                && (summaryDescription.IndexOf("declined", StringComparison.OrdinalIgnoreCase) >= 0
                    || summaryDescription.IndexOf("dropped", StringComparison.OrdinalIgnoreCase) >= 0
                    || summaryDescription.IndexOf("down ", StringComparison.OrdinalIgnoreCase) >= 0);
            bool grew = !string.IsNullOrWhiteSpace(summaryDescription)
                && (summaryDescription.IndexOf("grew", StringComparison.OrdinalIgnoreCase) >= 0
                    || summaryDescription.IndexOf("increased", StringComparison.OrdinalIgnoreCase) >= 0
                    || summaryDescription.IndexOf("up ", StringComparison.OrdinalIgnoreCase) >= 0);

            Color trendColor = declined ? Theme.Danger : (grew ? Theme.Success : Theme.TealDeep);
            string trendArrow = declined ? "\u25BC " : (grew ? "\u25B2 " : string.Empty);

            var host = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 12)
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            host.Controls.Add(new Label
            {
                Text = "2.  KEY FIGURES",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.Navy,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            }, 0, 0);

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 82,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            for (int i = 0; i < 4; i++)
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            grid.Controls.Add(CreateKpiTile("TOTAL", fmt(total), numericItems.Count + " item(s)", Theme.Navy), 0, 0);
            grid.Controls.Add(CreateKpiTile("HIGHEST", fmt(top.Item2), top.Item1, Theme.Success), 1, 0);
            grid.Controls.Add(CreateKpiTile("AVERAGE", fmt(avg), "per period / group", Theme.SlateBlue), 2, 0);
            grid.Controls.Add(CreateKpiTile(
                string.IsNullOrWhiteSpace(selectedPointHighlight) ? "LATEST" : "LATEST / TREND",
                trendArrow + fmt(latest.Item2),
                latest.Item1,
                trendColor), 3, 0);

            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            host.Controls.Add(grid, 0, 1);
            return host;
        }

        private static Panel CreateKpiTile(string label, string value, string sub, Color accent)
        {
            var tile = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 8, 0),
                Padding = new Padding(12, 8, 8, 8)
            };
            tile.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240)))
                    e.Graphics.DrawRectangle(pen, 0, 0, tile.Width - 1, tile.Height - 1);
                using (var bar = new SolidBrush(accent))
                    e.Graphics.FillRectangle(bar, 0, 0, tile.Width, 3);
            };
            tile.Controls.Add(new Label
            {
                Text = label,
                Font = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold),
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(10, 10)
            });
            tile.Controls.Add(new Label
            {
                Text = value,
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
                ForeColor = accent,
                AutoSize = true,
                Location = new Point(10, 29)
            });
            tile.Controls.Add(new Label
            {
                Text = sub ?? "-",
                Font = Theme.CaptionFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = false,
                Width = 170,
                Height = 18,
                AutoEllipsis = true,
                Location = new Point(10, 56)
            });
            return tile;
        }

        private static List<Tuple<string, Color, string>> BuildConciseInsights(
            string summaryDescription,
            List<string> observations)
        {
            var list = new List<Tuple<string, Color, string>>();
            Action<string> addLine = raw =>
            {
                if (string.IsNullOrWhiteSpace(raw)) return;
                string txt = raw.Trim();
                if (txt.Length > 190)
                {
                    int cut = txt.IndexOf(". ", 70, StringComparison.Ordinal);
                    if (cut > 0) txt = txt.Substring(0, cut + 1);
                }
                string lower = txt.ToLowerInvariant();
                if (lower.Contains("declin") || lower.Contains("drop") || lower.Contains("lowest") || lower.Contains("down") || lower.Contains("fell"))
                    list.Add(Tuple.Create("\u25BC", Theme.Danger, txt));
                else if (lower.Contains("risk") || lower.Contains("inactive") || lower.Contains("attention") || lower.Contains("warn") || lower.Contains("overdue"))
                    list.Add(Tuple.Create("\u26A0", Color.FromArgb(180, 83, 9), txt));
                else if (lower.Contains("grew") || lower.Contains("highest") || lower.Contains("top") || lower.Contains("lead") || lower.Contains("up ") || lower.Contains("peak"))
                    list.Add(Tuple.Create("\u25B2", Theme.Success, txt));
                else
                    list.Add(Tuple.Create("\u25CF", Theme.TealDeep, txt));
            };

            if (!string.IsNullOrWhiteSpace(summaryDescription)) addLine(summaryDescription);
            if (observations != null)
            {
                foreach (string obs in observations.Take(4)) addLine(obs);
            }
            return list;
        }

        private static Panel BuildKeyInsightsSection(List<Tuple<string, Color, string>> items)
        {
            var card = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.FromArgb(240, 249, 246),
                Padding = new Padding(14, 11, 14, 11),
                Margin = new Padding(0, 0, 0, 12)
            };
            card.Paint += (s, e) =>
            {
                using (var accent = new SolidBrush(Theme.TealDeep))
                    e.Graphics.FillRectangle(accent, 0, 0, 4, card.Height);
                using (var border = new Pen(Color.FromArgb(204, 229, 222), 1f))
                    e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
            };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24f));
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int r = 0;
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var hdr = new Label
            {
                Text = "3.  KEY INSIGHTS",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.TealDeep,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };
            stack.Controls.Add(hdr, 0, r);
            stack.SetColumnSpan(hdr, 2);
            r++;

            foreach (var item in items)
            {
                stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                stack.Controls.Add(new Label
                {
                    Text = item.Item1,
                    Font = Theme.DialogLabelFont,
                    ForeColor = item.Item2,
                    AutoSize = true,
                    Margin = new Padding(0, 1, 0, 4)
                }, 0, r);
                stack.Controls.Add(new Label
                {
                    Text = item.Item3,
                    Font = Theme.DialogHelperFont,
                    ForeColor = Theme.DialogTextPrimary,
                    AutoSize = true,
                    MaximumSize = new Size(730, 0),
                    Margin = new Padding(0, 2, 0, 4)
                }, 1, r);
                r++;
            }

            card.Controls.Add(stack);
            return card;
        }

        private Panel BuildRecommendedActionsSection(
            List<BiRecommendedActionDto> recommendations,
            Action<BiRecommendedActionDto> onRecommendationSelected)
        {
            var recContainer = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.FromArgb(255, 251, 235),
                Padding = new Padding(14, 11, 14, 11),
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
                Text = "4.  RECOMMENDED ACTIONS",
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
                    MaximumSize = new Size(495, 0),
                    Margin = new Padding(0, 0, 0, 2)
                });
                if (!string.IsNullOrWhiteSpace(rec.Rationale))
                {
                    textPanel.Controls.Add(new Label
                    {
                        Text = SimplifySentence(rec.Rationale),
                        Font = Theme.DialogHelperFont,
                        ForeColor = Theme.DialogTextSecondary,
                        AutoSize = true,
                        MaximumSize = new Size(495, 0),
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
            return recContainer;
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
