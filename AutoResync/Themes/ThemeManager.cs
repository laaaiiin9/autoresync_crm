using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoResync.Themes
{
    /// <summary>
    /// Recursively applies <see cref="Theme"/> tokens to any Form or Control hierarchy,
    /// enabling DoubleBuffering, flat DataGridView styling, hover tracking, and dark title bars
    /// across both .NET Framework 4.8 and .NET 10.
    /// </summary>
    public static class ThemeManager
    {
        private static readonly PropertyInfo DoubleBufferedProp =
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly HashSet<int> HookedGrids = new HashSet<int>();
        private static readonly HashSet<int> HookedButtons = new HashSet<int>();
        private static readonly HashSet<int> HookedCombos = new HashSet<int>();
        private static readonly HashSet<int> HookedTextBoxes = new HashSet<int>();
        private static readonly HashSet<int> HookedTabs = new HashSet<int>();
        private static readonly Dictionary<int, int> GridHoverRow = new Dictionary<int, int>();
        private static readonly HashSet<int> HoveredButtons = new HashSet<int>();
        private static readonly HashSet<int> PressedButtons = new HashSet<int>();

        private static readonly Color DisabledButtonBg = ColorTranslator.FromHtml("#E2E8F0");
        private static readonly Color DisabledButtonText = ColorTranslator.FromHtml("#64748B");
        private static readonly Color DisabledButtonBorder = ColorTranslator.FromHtml("#CBD5E1");

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int EM_SETMARGINS = 0x00D3;
        private const int EC_LEFTMARGIN = 0x0001;
        private const int EC_RIGHTMARGIN = 0x0002;
        private const int EM_SETCUEBANNER = 0x1501;

        public static void ApplyDarkScrollbars(Control ctrl)
        {
            // No-op in Light Mode (uses native light scrollbars)
        }

        /// <summary>
        /// Applies the active Theme recursively to a Form or UserControl with layout suspension.
        /// </summary>
        public static void ApplyTheme(Control root)
        {
            if (root == null || root.IsDisposed) return;

            root.SuspendLayout();
            try
            {
                EnableDoubleBuffering(root);

                if (root is Form form)
                {
                    form.BackColor = Theme.CanvasBackground;
                    form.ForeColor = Theme.TextPrimary;
                    ApplyTitleBarTheme(form);
                }
                else if (root is IThemeable themeableRoot)
                {
                    themeableRoot.ApplyTheme();
                }
                else if (root is UserControl)
                {
                    root.BackColor = Theme.CanvasBackground;
                    root.ForeColor = Theme.TextPrimary;
                }

                ApplyRecursive(root);
            }
            finally
            {
                root.ResumeLayout(true);
            }
        }

        public static void ApplyTitleBarTheme(Form form)
        {
            if (form == null || form.IsDisposed) return;
            try
            {
                if (!form.IsHandleCreated)
                {
                    form.HandleCreated -= Form_HandleCreatedForTitleBar;
                    form.HandleCreated += Form_HandleCreatedForTitleBar;
                    return;
                }

                // Always use dark Navy-harmonized title bar on Windows 10/11 (attr 20 = DWMWA_USE_IMMERSIVE_DARK_MODE)
                int useDark = 1;
                DwmSetWindowAttribute(form.Handle, 20, ref useDark, sizeof(int));

                // Windows 11 caption color (attr 35 = DWMWA_CAPTION_COLOR) in 0x00BBGGRR format for #141B2B
                int captionColor = (Theme.Navy.B << 16) | (Theme.Navy.G << 8) | Theme.Navy.R;
                DwmSetWindowAttribute(form.Handle, 35, ref captionColor, sizeof(int));

                // Windows 11 caption text color (attr 36 = DWMWA_TEXT_COLOR) = Mint #D3EAE3
                int textColor = (Theme.Mint.B << 16) | (Theme.Mint.G << 8) | Theme.Mint.R;
                DwmSetWindowAttribute(form.Handle, 36, ref textColor, sizeof(int));
            }
            catch
            {
                // Safely ignored on older Windows builds
            }
        }

        private static void Form_HandleCreatedForTitleBar(object sender, EventArgs e)
        {
            if (sender is Form form)
            {
                form.HandleCreated -= Form_HandleCreatedForTitleBar;
                ApplyTitleBarTheme(form);
            }
        }

        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null || DoubleBufferedProp == null) return;
            try
            {
                DoubleBufferedProp.SetValue(control, true, null);
            }
            catch { }
        }

        private static void ApplyRecursive(Control parent)
        {
            var children = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(children, 0);
            foreach (Control ctrl in children)
            {
                if (ctrl == null || ctrl.IsDisposed) continue;
                if (string.Equals(ctrl.Tag as string, "NoTheme", StringComparison.OrdinalIgnoreCase)) continue;

                EnableDoubleBuffering(ctrl);

                if (ctrl is IThemeable themeable)
                {
                    themeable.ApplyTheme();
                    // Custom themeable containers manage their own child chrome
                    if (ctrl.Name != null && (ctrl.Name.IndexOf("sidebar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              ctrl.Name.IndexOf("header", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              ctrl.Name.IndexOf("toast", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        continue;
                    }
                }
                else if (ctrl is DataGridView dgv)
                {
                    StyleDataGridView(dgv);
                }
                else if (ctrl is Button btn)
                {
                    StyleButton(btn);
                }
                else if (ctrl is TextBox tb)
                {
                    StyleTextBox(tb);
                }
                else if (ctrl is ComboBox cb)
                {
                    StyleComboBox(cb);
                }
                else if (ctrl is DateTimePicker dtp)
                {
                    dtp.Format = DateTimePickerFormat.Custom;
                    dtp.CustomFormat = "MMMM dd, yyyy";
                    if (dtp.Width > 0 && dtp.Width < 168 && dtp.Dock == DockStyle.None)
                    {
                        dtp.Width = 168;
                    }
                    dtp.CalendarMonthBackground = Theme.Surface;
                    dtp.CalendarTitleBackColor = Theme.SlateBlue;
                    dtp.CalendarTitleForeColor = Color.White;
                    dtp.CalendarForeColor = Theme.TextPrimary;
                }
                else if (ctrl is TabControl tab)
                {
                    StyleTabControl(tab);
                }
                else if (ctrl is ToolStrip strip)
                {
                    strip.Renderer = new ModernToolStripRenderer();
                    strip.BackColor = strip is StatusStrip ? Theme.Navy : Theme.Surface;
                    strip.ForeColor = strip is StatusStrip ? Theme.Mint : Theme.TextPrimary;
                }
                else if (ctrl is CheckBox chk)
                {
                    chk.ForeColor = Theme.TextPrimary;
                    chk.BackColor = Color.Transparent;
                }
                else if (ctrl is RadioButton rb)
                {
                    rb.ForeColor = Theme.TextPrimary;
                    rb.BackColor = Color.Transparent;
                }
                else if (ctrl is Label lbl)
                {
                    StyleLabel(lbl);
                }
                else if (ctrl is Panel pnl)
                {
                    StylePanel(pnl);
                }

                if (ctrl.HasChildren)
                {
                    ApplyRecursive(ctrl);
                }
            }
        }

        public static void StyleDataGridView(DataGridView dgv)
        {
            if (dgv == null) return;
            EnableDoubleBuffering(dgv);
            ApplyDarkScrollbars(dgv);

            dgv.BackgroundColor = Theme.GridRowBg;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Theme.GridLine;
            dgv.EnableHeadersVisualStyles = false;
            dgv.RowHeadersVisible = false;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 40;
            dgv.RowTemplate.Height = 38;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            dgv.ColumnHeadersDefaultCellStyle.BackColor = Theme.GridHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Theme.GridHeaderText;
            dgv.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBoldFont;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.GridHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.GridHeaderText;

            dgv.DefaultCellStyle.BackColor = Theme.GridRowBg;
            dgv.DefaultCellStyle.ForeColor = Theme.TextPrimary;
            dgv.DefaultCellStyle.Font = Theme.BodyFont;
            dgv.DefaultCellStyle.Padding = new Padding(10, 4, 10, 4);
            dgv.DefaultCellStyle.SelectionBackColor = Theme.GridSelectionBg;
            dgv.DefaultCellStyle.SelectionForeColor = Theme.GridSelectionText;

            dgv.AlternatingRowsDefaultCellStyle.BackColor = Theme.GridAltRowBg;
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = Theme.TextPrimary;
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = Theme.GridSelectionBg;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Theme.GridSelectionText;

            int id = dgv.GetHashCode();
            if (!HookedGrids.Contains(id))
            {
                HookedGrids.Add(id);
                dgv.CellPainting += (s, e) =>
                {
                    // Draw a crisp 2px Teal accent underline beneath the Navy header so it cleanly separates from row 0
                    if (e.RowIndex == -1 && e.ColumnIndex >= 0)
                    {
                        e.PaintBackground(e.ClipBounds, false);
                        e.PaintContent(e.ClipBounds);
                        using (var accentPen = new Pen(Theme.Teal, 2f))
                        {
                            e.Graphics.DrawLine(accentPen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                        }
                        e.Handled = true;
                    }
                    // Draw a crisp 3px Teal left indicator on the first cell of the selected row
                    else if (e.RowIndex >= 0 && e.ColumnIndex == 0 && (e.State & DataGridViewElementStates.Selected) != 0)
                    {
                        e.Paint(e.ClipBounds, DataGridViewPaintParts.All);
                        using (var bar = new SolidBrush(Theme.TealDeep))
                        {
                            e.Graphics.FillRectangle(bar, e.CellBounds.Left, e.CellBounds.Top + 2, 3, e.CellBounds.Height - 4);
                        }
                        e.Handled = true;
                    }
                };
                dgv.CellMouseEnter += (s, e) =>
                {
                    if (e.RowIndex < 0) return;
                    int prev = GridHoverRow.TryGetValue(id, out int oldIdx) ? oldIdx : -1;
                    if (prev == e.RowIndex) return;
                    GridHoverRow[id] = e.RowIndex;
                    if (prev >= 0 && prev < dgv.Rows.Count) dgv.InvalidateRow(prev);
                    if (e.RowIndex < dgv.Rows.Count) dgv.InvalidateRow(e.RowIndex);
                };
                dgv.CellMouseLeave += (s, e) =>
                {
                    if (GridHoverRow.TryGetValue(id, out int prev) && prev >= 0 && prev < dgv.Rows.Count)
                    {
                        GridHoverRow[id] = -1;
                        dgv.InvalidateRow(prev);
                    }
                };
                dgv.RowPrePaint += (s, e) =>
                {
                    if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
                    DataGridViewRow row = dgv.Rows[e.RowIndex];
                    if (row.Selected) return;
                    bool hovered = GridHoverRow.TryGetValue(id, out int hIdx) && hIdx == e.RowIndex;
                    if (hovered)
                        row.DefaultCellStyle.BackColor = Theme.GridHoverRowBg;
                    else
                        row.DefaultCellStyle.BackColor = (e.RowIndex % 2 == 1) ? Theme.GridAltRowBg : Theme.GridRowBg;
                };
                dgv.Paint += (s, e) =>
                {
                    if (dgv.Rows.Count > 0) return;
                    int top = dgv.ColumnHeadersVisible ? dgv.ColumnHeadersHeight : 0;
                    Rectangle emptyRect = new Rectangle(12, top + 12, Math.Max(0, dgv.ClientSize.Width - 24), Math.Max(0, dgv.ClientSize.Height - top - 24));
                    if (emptyRect.Height < 24) return;
                    TextRenderer.DrawText(
                        e.Graphics,
                        "No records found.",
                        Theme.BodyFont,
                        emptyRect,
                        Theme.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                };
                dgv.CellDoubleClick += (s, e) =>
                {
                    if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
                    if (Equals(dgv.Tag, "NoAutoRowModal")) return;
                    Form host = dgv.FindForm();
                    if (host != null)
                    {
                        string hostName = host.GetType().Name;
                        if (string.Equals(hostName, "DrilldownTableModal", StringComparison.Ordinal) ||
                            string.Equals(hostName, "PlatformRecordDetailModal", StringComparison.Ordinal))
                        {
                            return;
                        }
                    }
                    ShowRowDetailsModal(dgv, dgv.Rows[e.RowIndex]);
                };
                dgv.Disposed += (s, e) =>
                {
                    HookedGrids.Remove(id);
                    GridHoverRow.Remove(id);
                };
            }
        }

        public static void ShowRowDetailsModal(DataGridView dgv, DataGridViewRow row)
        {
            if (dgv == null || row == null || row.IsNewRow) return;

            var modal = new Form
            {
                Text = "Record Details",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                Size = new Size(520, 480),
                BackColor = Theme.Surface,
                Font = Theme.BodyFont,
                AutoScaleMode = AutoScaleMode.Dpi
            };
            EnableDoubleBuffering(modal);
            ApplyTitleBarTheme(modal);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = Theme.Navy,
                Padding = new Padding(20, 0, 20, 0)
            };
            var lblTitle = new Label
            {
                Text = "Record Information",
                Dock = DockStyle.Fill,
                Font = Theme.SectionFont,
                ForeColor = Theme.Mint,
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(lblTitle);

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = Theme.CanvasBackground,
                Padding = new Padding(16, 10, 16, 10)
            };
            var btnClose = new Button
            {
                Name = "btnCloseRowDetails",
                Text = "Close",
                Dock = DockStyle.Right,
                Width = 96
            };
            btnClose.Click += (s, e) => modal.Close();
            StyleButton(btnClose);
            footer.Controls.Add(btnClose);

            var body = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Theme.Surface,
                Padding = new Padding(20, 14, 20, 14)
            };

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                BackColor = Theme.Surface
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));

            int rowIdx = 0;
            foreach (DataGridViewColumn col in dgv.Columns)
            {
                if (!col.Visible) continue;
                object raw = row.Cells[col.Index].FormattedValue ?? row.Cells[col.Index].Value;
                string valueText = raw == null || string.IsNullOrWhiteSpace(raw.ToString()) ? "-" : raw.ToString().Trim();

                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                var lblKey = new Label
                {
                    Text = string.IsNullOrWhiteSpace(col.HeaderText) ? col.Name : col.HeaderText,
                    Font = Theme.BodyBoldFont,
                    ForeColor = Theme.TextSecondary,
                    AutoSize = true,
                    Padding = new Padding(4, 7, 8, 7),
                    Dock = DockStyle.Fill
                };
                var lblVal = new Label
                {
                    Text = valueText,
                    Font = Theme.BodyFont,
                    ForeColor = Theme.TextPrimary,
                    AutoSize = true,
                    MaximumSize = new Size(275, 0),
                    Padding = new Padding(4, 7, 4, 7),
                    Dock = DockStyle.Fill
                };

                table.Controls.Add(lblKey, 0, rowIdx);
                table.Controls.Add(lblVal, 1, rowIdx);
                rowIdx++;
            }

            body.Controls.Add(table);
            modal.Controls.Add(body);
            modal.Controls.Add(footer);
            modal.Controls.Add(header);
            modal.CancelButton = btnClose;

            IWin32Window owner = dgv.FindForm();
            modal.ShowDialog(owner);
            modal.Dispose();
        }

        public static void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.IsDisposed || ctrl.Width <= 2 || ctrl.Height <= 2) return;
            try
            {
                var rect = new Rectangle(0, 0, ctrl.Width, ctrl.Height);
                using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, radius))
                {
                    Region oldRegion = ctrl.Region;
                    ctrl.Region = new Region(path);
                    if (oldRegion != null) oldRegion.Dispose();
                }
            }
            catch { }
        }

        public static void StyleButton(Button btn)
        {
            if (btn == null) return;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = btn.Enabled ? Cursors.Hand : Cursors.Default;
            if (btn.Region != null) { btn.Region.Dispose(); btn.Region = null; }

            if (btn.Parent is FlowLayoutPanel flp &&
                flp.Name != null &&
                flp.Name.IndexOf("action", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (btn.Height < 34) btn.Height = 34;
                btn.Margin = new Padding(0, 0, 8, 4);
                btn.Padding = new Padding(10, 0, 10, 0);
            }

            ApplyButtonPalette(btn);
            EnsureButtonWidthFitsText(btn);

            int id = btn.GetHashCode();
            if (!HookedButtons.Contains(id))
            {
                HookedButtons.Add(id);
                btn.Paint += Button_SmoothRoundedPaint;
                btn.MouseEnter += (s, e) => { HoveredButtons.Add(id); btn.Invalidate(); };
                btn.MouseLeave += (s, e) => { HoveredButtons.Remove(id); PressedButtons.Remove(id); btn.Invalidate(); };
                btn.MouseDown += (s, e) => { PressedButtons.Add(id); btn.Invalidate(); };
                btn.MouseUp += (s, e) => { PressedButtons.Remove(id); btn.Invalidate(); };
                btn.TextChanged += (s, e) => { EnsureButtonWidthFitsText(btn); btn.Invalidate(); };
                btn.EnabledChanged += (s, e) =>
                {
                    btn.Cursor = btn.Enabled ? Cursors.Hand : Cursors.Default;
                    ApplyButtonPalette(btn);
                    btn.Invalidate();
                };
                btn.Disposed += (s, e) =>
                {
                    HookedButtons.Remove(id);
                    HoveredButtons.Remove(id);
                    PressedButtons.Remove(id);
                };
            }
        }

        private static void Button_SmoothRoundedPaint(object sender, PaintEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null || btn.IsDisposed || btn.Width < 4 || btn.Height < 4) return;

            int id = btn.GetHashCode();
            bool hovered = btn.Enabled && HoveredButtons.Contains(id);
            bool pressed = btn.Enabled && PressedButtons.Contains(id);

            Color parentBg = btn.Parent != null ? btn.Parent.BackColor : Theme.CanvasBackground;
            if (parentBg == Color.Transparent) parentBg = Theme.CanvasBackground;

            ResolveButtonColors(btn, hovered, pressed, out Color fillColor, out Color textColor, out Color borderColor, out bool drawBorder);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Paint clean parent background behind rounded corners (zero jagged Region clipping!)
            using (var bgBrush = new SolidBrush(parentBg))
            {
                e.Graphics.FillRectangle(bgBrush, btn.ClientRectangle);
            }

            Rectangle rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
            using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, 6))
            {
                using (var fill = new SolidBrush(fillColor))
                    e.Graphics.FillPath(fill, path);

                if (drawBorder)
                {
                    using (var pen = new Pen(borderColor, 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                btn.Text ?? string.Empty,
                btn.Font ?? Theme.BodyFont,
                btn.ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static void ResolveButtonColors(
            Button btn,
            bool hovered,
            bool pressed,
            out Color fill,
            out Color text,
            out Color border,
            out bool drawBorder)
        {
            if (!btn.Enabled)
            {
                fill = DisabledButtonBg;
                text = DisabledButtonText;
                border = DisabledButtonBorder;
                drawBorder = true;
                return;
            }

            string name = (btn.Name ?? string.Empty).ToLowerInvariant();
            string label = (btn.Text ?? string.Empty).ToLowerInvariant();

            bool isPrimary = name.Contains("add") || name.Contains("save") || name.Contains("apply") ||
                             name.Contains("generate") || name.Contains("assign") || name.Contains("login") ||
                             name.Contains("signin") || name.Contains("accept") || name.Contains("existing") ||
                             label.StartsWith("+ ");
            bool isDanger = name.Contains("deactivate") || name.Contains("archive") || name.Contains("delete") ||
                            name.Contains("void") || name.Contains("reject") || name.Contains("decline") ||
                            name.Contains("suspend");
            bool isSuccess = name.Contains("restore") || name.Contains("approve") || name.Contains("discount") ||
                             name.Contains("exportcsv") || name.Contains("verify");

            if (isPrimary)
            {
                fill = pressed ? Theme.PrimaryButtonPressed : (hovered ? Theme.PrimaryButtonHover : Theme.PrimaryButtonBg);
                text = Color.White;
                border = fill;
                drawBorder = false;
            }
            else if (isDanger)
            {
                fill = pressed ? ColorTranslator.FromHtml("#FECACA") : (hovered ? Theme.ErrorBannerBg : Theme.Surface);
                text = Theme.Danger;
                border = ColorTranslator.FromHtml("#FCA5A5");
                drawBorder = true;
            }
            else if (isSuccess)
            {
                fill = pressed ? Theme.Mint : (hovered ? Theme.SuccessBannerBg : Theme.Surface);
                text = Theme.Success;
                border = ColorTranslator.FromHtml("#86EFAC");
                drawBorder = true;
            }
            else
            {
                fill = pressed ? Theme.Mint : (hovered ? Theme.SurfaceHover : Theme.Surface);
                text = Theme.Navy;
                border = Theme.Border;
                drawBorder = true;
            }
        }

        private static void EnsureButtonWidthFitsText(Button btn)
        {
            if (btn == null || btn.IsDisposed || string.IsNullOrWhiteSpace(btn.Text)) return;
            if (!(btn.Parent is FlowLayoutPanel)) return;

            Size textSize = TextRenderer.MeasureText(btn.Text, btn.Font ?? Theme.BodyFont);
            int minWidth = textSize.Width + btn.Padding.Horizontal + 22;
            if (btn.Width < minWidth)
            {
                btn.Width = minWidth;
            }
        }

        private static void ApplyButtonPalette(Button btn)
        {
            if (btn == null || btn.IsDisposed) return;
            ResolveButtonColors(btn, false, false, out Color fill, out Color text, out _, out _);
            btn.BackColor = fill;
            btn.ForeColor = text;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = fill;
            btn.FlatAppearance.MouseDownBackColor = fill;
            if (btn.Enabled && (text == Color.White))
            {
                btn.Font = Theme.ButtonFont;
            }
        }

        private static void StyleTextBox(TextBox tb)
        {
            if (tb.BorderStyle == BorderStyle.None ||
                (tb.Parent != null && string.Equals(tb.Parent.Tag as string, "ModernInputHost", StringComparison.Ordinal)))
            {
                return;
            }
            tb.BackColor = tb.ReadOnly ? Theme.CanvasBackground : Theme.InputBackground;
            tb.ForeColor = Theme.TextPrimary;
            tb.BorderStyle = BorderStyle.FixedSingle;
            if (!tb.Multiline && tb.Height < 30)
            {
                tb.MinimumSize = new Size(0, 30);
            }

            ApplyTextBoxInnerMargins(tb);
            int id = tb.GetHashCode();
            if (!HookedTextBoxes.Contains(id))
            {
                HookedTextBoxes.Add(id);
                tb.HandleCreated += (s, e) => ApplyTextBoxInnerMargins(tb);
                tb.Disposed += (s, e) => HookedTextBoxes.Remove(id);
            }
        }

        private static void ApplyTextBoxInnerMargins(TextBox tb)
        {
            if (tb == null || tb.IsDisposed || !tb.IsHandleCreated) return;
            try
            {
                int margins = (8 << 16) | 8;
                SendMessage(tb.Handle, EM_SETMARGINS, (IntPtr)(EC_LEFTMARGIN | EC_RIGHTMARGIN), (IntPtr)margins);
                if (tb.Name != null && tb.Name.IndexOf("search", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, "Search records...");
                }
            }
            catch { }
        }

        private static void StyleComboBox(ComboBox cb)
        {
            cb.BackColor = Theme.InputBackground;
            cb.ForeColor = Theme.TextPrimary;
            cb.FlatStyle = FlatStyle.Standard;
            cb.Font = Theme.BodyFont;
            cb.IntegralHeight = false;
            cb.MaxDropDownItems = 10;
            cb.DropDownHeight = 270;

            int id = cb.GetHashCode();
            if (!HookedCombos.Contains(id) && cb.DropDownStyle == ComboBoxStyle.DropDownList)
            {
                HookedCombos.Add(id);
                cb.ItemHeight = 26;
                cb.DrawMode = DrawMode.OwnerDrawFixed;
                cb.DrawItem += (s, e) =>
                {
                    if (e.Index < 0 || e.Index >= cb.Items.Count) return;
                    bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
                    bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

                    Color bg = isEditBox
                        ? ColorTranslator.FromHtml("#F8FBFA")
                        : (isSelected ? Theme.Mint : Theme.Surface);
                    Color fg = Theme.Navy;

                    using (var fill = new SolidBrush(bg))
                        e.Graphics.FillRectangle(fill, e.Bounds);

                    if (!isEditBox && isSelected)
                    {
                        using (var accent = new SolidBrush(Theme.TealDeep))
                            e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + 2, 3, e.Bounds.Height - 4);
                    }

                    Rectangle textRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 16), e.Bounds.Height);
                    string itemText = cb.GetItemText(cb.Items[e.Index]);
                    TextRenderer.DrawText(
                        e.Graphics,
                        itemText,
                        (!isEditBox && isSelected) ? Theme.BodyBoldFont : Theme.BodyFont,
                        textRect,
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                    if (!isEditBox)
                    {
                        using (var sep = new Pen(Theme.GridLine))
                            e.Graphics.DrawLine(sep, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                    }
                };
                cb.Disposed += (s, e) => HookedCombos.Remove(id);
            }
        }

        private static void StyleTabControl(TabControl tab)
        {
            tab.Font = Theme.BodyFont;
            foreach (TabPage tp in tab.TabPages)
            {
                tp.BackColor = Theme.Surface;
                tp.ForeColor = Theme.TextPrimary;
                tp.UseVisualStyleBackColor = false;
            }

            int id = tab.GetHashCode();
            if (!HookedTabs.Contains(id))
            {
                HookedTabs.Add(id);
                ModernTabPainter.Attach(tab);
                tab.Disposed += (s, e) => HookedTabs.Remove(id);
            }
        }

        private static void StyleLabel(Label lbl)
        {
            string name = (lbl.Name ?? string.Empty).ToLowerInvariant();
            if (name == "lblerror" || name.EndsWith("errorbanner"))
            {
                lbl.BackColor = Theme.ErrorBannerBg;
                lbl.ForeColor = Theme.ErrorBannerText;
                return;
            }
            if (name.Contains("error"))
            {
                lbl.BackColor = Color.Transparent;
                lbl.ForeColor = Theme.DialogError;
                return;
            }
            if (name.Contains("title") && !name.Contains("subtitle"))
            {
                lbl.ForeColor = Theme.TextPrimary;
                return;
            }
            if (name.Contains("subtitle") || name.Contains("hint") || name.Contains("count"))
            {
                lbl.ForeColor = Theme.TextSecondary;
                return;
            }
            if (name.Contains("quota") || name.Contains("accent"))
            {
                lbl.ForeColor = Theme.IsDark ? Theme.TealLight : Theme.TealDeep;
                return;
            }
            lbl.ForeColor = Theme.TextPrimary;
        }

        /// <summary>
        /// Upgrades flat FixedSingle TextBoxes inside a form/container to rounded modern input frames
        /// (#94A3B8 border, #1D4ED8 focus ring, clean padding) matching BaseDialog / FormField.
        /// Preserves Visual Studio Designer compatibility by wrapping at runtime.
        /// </summary>
        public static void ApplyModernInputFrames(Control root)
        {
            if (root == null || root.IsDisposed) return;

            var snapshot = new Control[root.Controls.Count];
            root.Controls.CopyTo(snapshot, 0);

            foreach (Control ctrl in snapshot)
            {
                if (ctrl == null || ctrl.IsDisposed) continue;
                if (string.Equals(ctrl.Tag as string, "ModernInputHost", StringComparison.Ordinal)) continue;

                if (ctrl is Label lbl && lbl.Name != null && lbl.Name.StartsWith("lblSec", StringComparison.OrdinalIgnoreCase))
                {
                    lbl.ForeColor = Theme.DialogPrimary;
                    lbl.Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold);
                    continue;
                }

                if (ctrl is TextBox tb && tb.Parent != null && !string.Equals(tb.Parent.Tag as string, "ModernInputHost", StringComparison.Ordinal))
                {
                    WrapTextBoxInRoundedFrame(tb);
                    continue;
                }

                if (ctrl.HasChildren && !(ctrl is DataGridView))
                {
                    ApplyModernInputFrames(ctrl);
                }
            }
        }

        public static Panel WrapTextBoxInRoundedFrame(TextBox tb, int minHeight = 34)
        {
            if (tb == null || tb.Parent == null) return null;
            if (string.Equals(tb.Parent.Tag as string, "ModernInputHost", StringComparison.Ordinal))
                return tb.Parent as Panel;

            Control parent = tb.Parent;
            int zIndex = parent.Controls.GetChildIndex(tb);
            bool isTableCell = parent is TableLayoutPanel;
            TableLayoutPanelCellPosition cellPos = isTableCell
                ? ((TableLayoutPanel)parent).GetPositionFromControl(tb)
                : new TableLayoutPanelCellPosition(-1, -1);

            int frameHeight = tb.Multiline ? Math.Max(72, tb.Height + 10) : Math.Max(minHeight, tb.Height + 8);
            var host = new Panel
            {
                Tag = "ModernInputHost",
                BackColor = Color.White,
                Dock = tb.Dock,
                Anchor = tb.Anchor,
                Location = new Point(tb.Left, Math.Max(0, tb.Top - 2)),
                Size = new Size(tb.Width, frameHeight),
                MinimumSize = new Size(0, frameHeight),
                Margin = tb.Margin,
                TabIndex = tb.TabIndex,
                Visible = tb.Visible
            };
            EnableDoubleBuffering(host);

            bool focused = false;
            host.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, Math.Max(1, host.Width - 1), Math.Max(1, host.Height - 1));
                using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, 6))
                {
                    using (var fill = new SolidBrush(tb.ReadOnly ? Color.FromArgb(248, 250, 252) : Color.White))
                        e.Graphics.FillPath(fill, path);
                    using (var pen = new Pen(focused ? Theme.DialogPrimary : Theme.DialogInputBorder, focused ? 1.6f : 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            tb.Enter += (s, e) => { focused = true; host.Invalidate(); };
            tb.Leave += (s, e) => { focused = false; host.Invalidate(); };
            host.Click += (s, e) => tb.Focus();

            parent.SuspendLayout();
            try
            {
                parent.Controls.Remove(tb);
                tb.Tag = "NoTheme";
                tb.MinimumSize = Size.Empty;
                tb.BorderStyle = BorderStyle.None;
                tb.Dock = DockStyle.None;
                tb.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
                tb.BackColor = tb.ReadOnly ? Color.FromArgb(248, 250, 252) : Color.White;
                tb.ForeColor = Theme.DialogTextPrimary;

                Action layoutInner = () =>
                {
                    int padX = 10;
                    int innerW = Math.Max(20, host.ClientSize.Width - padX * 2);
                    if (tb.Multiline)
                    {
                        tb.Location = new Point(padX, 8);
                        tb.Size = new Size(innerW, Math.Max(20, host.ClientSize.Height - 16));
                    }
                    else
                    {
                        int y = Math.Max(4, (host.ClientSize.Height - tb.PreferredHeight) / 2);
                        tb.Location = new Point(padX, y);
                        tb.Size = new Size(innerW, tb.PreferredHeight);
                    }
                };

                host.Controls.Add(tb);
                host.Resize += (s, e) => layoutInner();
                layoutInner();

                if (isTableCell)
                {
                    ((TableLayoutPanel)parent).Controls.Add(host, cellPos.Column, cellPos.Row);
                }
                else
                {
                    parent.Controls.Add(host);
                    parent.Controls.SetChildIndex(host, zIndex);
                }
            }
            finally
            {
                parent.ResumeLayout(true);
            }

            return host;
        }

        private static void StylePanel(Panel pnl)
        {
            if (pnl.AutoScroll) ApplyDarkScrollbars(pnl);
            string name = (pnl.Name ?? string.Empty).ToLowerInvariant();
            if (name.Contains("error"))
            {
                pnl.BackColor = Theme.ErrorBannerBg;
                return;
            }
            if (name.Contains("toolbar") || name.Contains("pagination") || name.Contains("summary") ||
                name.Contains("filter") || name.Contains("card") || name.Contains("footer") || name.Contains("quota"))
            {
                pnl.BackColor = Theme.Surface;
                return;
            }
            if (name.Contains("header") || name.Contains("actions") || name.Contains("scroll") ||
                name.Contains("kpi") || name.Contains("chart") || name.Contains("bi"))
            {
                pnl.BackColor = Theme.CanvasBackground;
                return;
            }
            if (pnl.BackColor == Color.White || pnl.BackColor == Color.FromArgb(248, 250, 252))
                pnl.BackColor = Theme.Surface;
            else if (pnl.BackColor == Color.FromArgb(245, 247, 250) || pnl.BackColor == Color.FromArgb(247, 249, 252))
                pnl.BackColor = Theme.CanvasBackground;
        }
    }
}
