using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Shared modern dialog shell:
    /// - Single #15192B header bar with title & close (X) button (no duplicate OS title bar)
    /// - Optional #F1F5F9 info strip and top error banner
    /// - #FFFFFF scrollable body with 24px padding
    /// - Fixed footer with right-aligned Cancel and Primary (#1D4ED8) buttons + marquee loading state
    /// - Enter submits, Esc cancels, unsaved-changes guard inherited from BaseForm.
    /// </summary>
    public class BaseDialog : BaseForm
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        protected Panel HeaderPanel { get; private set; }
        protected Label HeaderTitleLabel { get; private set; }
        protected Panel InfoStripPanel { get; private set; }
        protected Label InfoStripLabel { get; private set; }
        protected Panel ErrorBannerPanel { get; private set; }
        protected Label ErrorBannerLabel { get; private set; }
        protected Panel BodyPanel { get; private set; }

        public void AddContent(Control control)
        {
            if (control != null) BodyPanel.Controls.Add(control);
        }
        protected Panel FooterPanel { get; private set; }
        protected Button PrimaryButton { get; private set; }
        protected Button CancelDialogButton { get; private set; }
        private readonly ProgressBar _progressBar;
        private bool _isSubmitting;

        public BaseDialog()
            : this("Dialog", "Save", null, 580, 680)
        {
        }

        public BaseDialog(
            string title,
            string primaryButtonText = "Save",
            string infoBannerText = null,
            int width = 580,
            int height = 680)
        {
            Text = title ?? string.Empty;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Size = new Size(width, height);
            MinimumSize = new Size(460, 420);
            BackColor = Theme.DialogBodyBg;
            ForeColor = Theme.DialogTextPrimary;
            Font = Theme.DialogInputFont;
            Padding = new Padding(1); // 1px crisp outer dialog frame

            Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.DialogInputBorder, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            };

            // 1. Dark Navy Header (#15192B) with Title & Close (X)
            HeaderPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Theme.DialogHeaderBg,
                Padding = new Padding(Theme.DialogPadding, 0, 12, 0),
                Tag = "NoTheme"
            };
            HeaderPanel.MouseDown += DragHeader_MouseDown;

            HeaderTitleLabel = new Label
            {
                Text = title ?? string.Empty,
                Font = Theme.DialogTitleFont,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = "NoTheme"
            };
            HeaderTitleLabel.MouseDown += DragHeader_MouseDown;

            var btnClose = new Button
            {
                Text = "\u2715",
                AccessibleName = "Close dialog",
                Dock = DockStyle.Right,
                Width = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.DialogHeaderBg,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false,
                Tag = "NoTheme"
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#242B45");
            btnClose.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            HeaderPanel.Controls.Add(HeaderTitleLabel);
            HeaderPanel.Controls.Add(btnClose);

            // 2. Optional subtle Info Strip (#F1F5F9)
            InfoStripPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Theme.DialogInfoStripBg,
                Padding = new Padding(Theme.DialogPadding, 0, Theme.DialogPadding, 0),
                Visible = !string.IsNullOrWhiteSpace(infoBannerText),
                Tag = "NoTheme"
            };
            InfoStripPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.DialogDivider))
                    e.Graphics.DrawLine(pen, 0, InfoStripPanel.Height - 1, InfoStripPanel.Width, InfoStripPanel.Height - 1);
            };
            InfoStripLabel = new Label
            {
                Text = infoBannerText ?? string.Empty,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = "NoTheme"
            };
            InfoStripPanel.Controls.Add(InfoStripLabel);

            // 3. Top Server Error Banner (shown only on API/server failure)
            ErrorBannerPanel = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Theme.ErrorBannerBg,
                Padding = new Padding(Theme.DialogPadding, 10, Theme.DialogPadding, 10),
                Visible = false,
                Tag = "NoTheme"
            };
            ErrorBannerLabel = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogError,
                BackColor = Color.Transparent,
                Tag = "NoTheme"
            };
            ErrorBannerPanel.Controls.Add(ErrorBannerLabel);

            // 4. Fixed Footer with right-aligned Cancel and Primary button
            FooterPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                BackColor = Theme.DialogBodyBg,
                Padding = new Padding(Theme.DialogPadding, 14, Theme.DialogPadding, 14),
                Tag = "NoTheme"
            };
            FooterPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.DialogDivider))
                    e.Graphics.DrawLine(pen, 0, 0, FooterPanel.Width, 0);
            };

            PrimaryButton = CreateDialogButton(primaryButtonText, isPrimary: true, isDestructive: false);
            PrimaryButton.Dock = DockStyle.Right;
            PrimaryButton.Width = Math.Max(104, TextRenderer.MeasureText(primaryButtonText ?? "Save", Theme.DialogButtonFont).Width + 36);
            PrimaryButton.Click += async (s, e) => await HandlePrimaryClickAsync();

            var spacer = new Panel { Dock = DockStyle.Right, Width = 12, BackColor = Color.Transparent, Tag = "NoTheme" };

            CancelDialogButton = CreateDialogButton("Cancel", isPrimary: false, isDestructive: false);
            CancelDialogButton.Dock = DockStyle.Right;
            CancelDialogButton.Width = 96;
            CancelDialogButton.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Left,
                Width = 140,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 28,
                Visible = false
            };

            FooterPanel.Controls.Add(_progressBar);
            FooterPanel.Controls.Add(CancelDialogButton);
            FooterPanel.Controls.Add(spacer);
            FooterPanel.Controls.Add(PrimaryButton);

            // 5. Scrollable White Body (24px padding)
            BodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Theme.DialogBodyBg,
                Padding = new Padding(Theme.DialogPadding, 16, Theme.DialogPadding, 20),
                Tag = "NoTheme"
            };

            Controls.Add(BodyPanel);
            Controls.Add(ErrorBannerPanel);
            Controls.Add(InfoStripPanel);
            Controls.Add(FooterPanel);
            Controls.Add(HeaderPanel);

            AcceptButton = PrimaryButton;
            CancelButton = CancelDialogButton;
        }

        protected override bool AutoApplyTheme => false;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode) return;
            CenterAndClampToScreen();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (DesignMode) return;
            CenterAndClampToScreen();
        }

        private void CenterAndClampToScreen()
        {
            Rectangle area = Owner != null
                ? Screen.FromControl(Owner).WorkingArea
                : Screen.FromPoint(Cursor.Position).WorkingArea;

            int maxW = Math.Max(460, area.Width - 48);
            int maxH = Math.Max(420, area.Height - 48);
            if (Width > maxW) Width = maxW;
            if (Height > maxH) Height = maxH;

            int x, y;
            if (Owner != null && Owner.WindowState != FormWindowState.Minimized)
            {
                x = Owner.Left + (Owner.Width - Width) / 2;
                y = Owner.Top + (Owner.Height - Height) / 2;
            }
            else
            {
                x = area.Left + (area.Width - Width) / 2;
                y = area.Top + (area.Height - Height) / 2;
            }

            x = Math.Max(area.Left + 16, Math.Min(x, area.Right - Width - 16));
            y = Math.Max(area.Top + 16, Math.Min(y, area.Bottom - Height - 16));
            Location = new Point(x, y);
        }

        public static Button CreateDialogButton(string text, bool isPrimary, bool isDestructive)
        {
            var btn = new Button
            {
                Text = text ?? string.Empty,
                AccessibleName = text ?? string.Empty,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.DialogButtonFont,
                Cursor = Cursors.Hand,
                Height = 38,
                Tag = "NoTheme"
            };
            btn.FlatAppearance.BorderSize = 0;

            bool isHovered = false;
            bool isPressed = false;
            btn.MouseEnter += (s, e) => { isHovered = true; btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { isHovered = false; isPressed = false; btn.Invalidate(); };
            btn.MouseDown += (s, e) => { isPressed = true; btn.Invalidate(); };
            btn.MouseUp += (s, e) => { isPressed = false; btn.Invalidate(); };
            btn.EnabledChanged += (s, e) => { btn.Cursor = btn.Enabled ? Cursors.Hand : Cursors.Default; btn.Invalidate(); };

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                Color parentBg = btn.Parent != null ? btn.Parent.BackColor : Theme.DialogBodyBg;
                if (parentBg == Color.Transparent) parentBg = Theme.DialogBodyBg;
                using (var bg = new SolidBrush(parentBg))
                    e.Graphics.FillRectangle(bg, btn.ClientRectangle);

                Color fill;
                Color fg;
                Color border = ColorTranslator.FromHtml("#CBD5E1");
                bool drawBorder = false;

                if (!btn.Enabled)
                {
                    fill = ColorTranslator.FromHtml("#E2E8F0");
                    fg = ColorTranslator.FromHtml("#94A3B8");
                    drawBorder = true;
                }
                else if (isPrimary)
                {
                    fill = isPressed ? Theme.DialogPrimaryPressed : (isHovered ? Theme.DialogPrimaryHover : Theme.DialogPrimary);
                    fg = Color.White;
                }
                else if (isDestructive)
                {
                    fill = isPressed ? Theme.DangerHover : (isHovered ? Theme.DangerHover : Theme.DialogError);
                    fg = Color.White;
                }
                else
                {
                    fill = isPressed ? Theme.DialogDivider : (isHovered ? Theme.DialogInfoStripBg : Color.White);
                    fg = Theme.DialogTextPrimary;
                    drawBorder = true;
                }

                Rectangle r = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
                using (GraphicsPath p = Theme.CreateRoundedRectPath(r, 6))
                {
                    using (var fillBr = new SolidBrush(fill))
                        e.Graphics.FillPath(fillBr, p);
                    if (drawBorder)
                    {
                        using (var pen = new Pen(border, 1f))
                            e.Graphics.DrawPath(pen, p);
                    }
                }

                TextRenderer.DrawText(
                    e.Graphics,
                    btn.Text ?? string.Empty,
                    btn.Font,
                    btn.ClientRectangle,
                    fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };

            return btn;
        }

        public static Panel CreateSectionHeading(string title, int topMargin = 16)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                Margin = new Padding(0, topMargin, 0, 8),
                BackColor = Color.Transparent,
                Tag = "NoTheme"
            };
            var lbl = new Label
            {
                Text = title ?? string.Empty,
                Font = Theme.DialogSectionFont,
                ForeColor = Theme.DialogPrimary,
                AutoSize = true,
                Location = new Point(0, 0),
                BackColor = Color.Transparent,
                Tag = "NoTheme"
            };
            panel.Controls.Add(lbl);
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.DialogDivider, 1f))
                {
                    e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
                }
            };
            return panel;
        }

        protected void ShowDialogError(string message)
        {
            ErrorBannerLabel.Text = string.IsNullOrWhiteSpace(message) ? string.Empty : ("\u26A0  " + message);
            ErrorBannerPanel.Visible = !string.IsNullOrWhiteSpace(message);
        }

        protected void ClearDialogError()
        {
            ErrorBannerLabel.Text = string.Empty;
            ErrorBannerPanel.Visible = false;
        }

        private async Task HandlePrimaryClickAsync()
        {
            if (_isSubmitting) return;
            ClearDialogError();
            _isSubmitting = true;
            SetBusy(true);
            try
            {
                bool saved = await OnSubmitAsync();
                if (saved)
                {
                    ClearDirty();
                    AllowCloseWithoutPrompt();
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowDialogError(UserMessageService.FormatUserMessage(ex));
            }
            finally
            {
                _isSubmitting = false;
                SetBusy(false);
            }
        }

        protected virtual Task<bool> OnSubmitAsync()
        {
            return Task.FromResult(true);
        }

        private void SetBusy(bool busy)
        {
            PrimaryButton.Enabled = !busy;
            CancelDialogButton.Enabled = !busy;
            _progressBar.Visible = busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void DragHeader_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
            }
        }
    }
}
