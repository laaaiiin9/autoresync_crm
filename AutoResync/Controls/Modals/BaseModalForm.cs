using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Controls.Modals
{
    /// <summary>
    /// Reusable modal dialog shell for Create and Edit CRUD workflows.
    /// </summary>
    public class BaseModalForm : BaseForm
    {
        protected Panel BodyPanel { get; private set; }
        protected Button SaveButton { get; private set; }
        protected Button CancelModalButton { get; private set; }
        protected Label ModalErrorLabel { get; private set; }
        private readonly ProgressBar _saveProgress;

        public BaseModalForm(string title, string saveButtonText = "Save", int width = 520, int height = 520)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Size = new Size(width, height);
            BackColor = Theme.Surface;
            Font = Theme.BodyFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            ThemeManager.ApplyTitleBarTheme(this);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = AppTheme.Surface,
                Padding = new Padding(20, 14, 20, 10)
            };
            header.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = AppTheme.MainText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(lblTitle);

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = AppTheme.Background,
                Padding = new Padding(20, 12, 20, 12)
            };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
                }
            };

            SaveButton = new Button
            {
                Name = "btnSaveModal",
                Text = saveButtonText,
                Dock = DockStyle.Right,
                Width = 116,
                Font = Theme.ButtonFont,
                Cursor = Cursors.Hand
            };
            ThemeManager.StyleButton(SaveButton);
            SaveButton.Click += async (s, e) => await HandleSaveClickAsync();

            var spacer = new Panel { Dock = DockStyle.Right, Width = 10 };

            CancelModalButton = new Button
            {
                Name = "btnCancelModal",
                Text = "Cancel",
                Dock = DockStyle.Right,
                Width = 96,
                Cursor = Cursors.Hand
            };
            ThemeManager.StyleButton(CancelModalButton);
            CancelModalButton.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            ModalErrorLabel = new Label
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = 36,
                BackColor = Theme.ErrorBannerBg,
                ForeColor = Theme.ErrorBannerText,
                Font = Theme.CaptionBoldFont,
                Padding = new Padding(20, 6, 20, 6),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };

            _saveProgress = new ProgressBar
            {
                Dock = DockStyle.Left,
                Width = 140,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 28,
                Visible = false
            };

            footer.Controls.Add(_saveProgress);
            footer.Controls.Add(CancelModalButton);
            footer.Controls.Add(spacer);
            footer.Controls.Add(SaveButton);

            BodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = AppTheme.Surface,
                Padding = new Padding(20)
            };

            Controls.Add(BodyPanel);
            Controls.Add(ModalErrorLabel);
            Controls.Add(footer);
            Controls.Add(header);

            AcceptButton = SaveButton;
            CancelButton = CancelModalButton;
        }

        private async Task HandleSaveClickAsync()
        {
            ModalErrorLabel.Visible = false;
            SetSaving(true);
            try
            {
                bool ok = await OnSaveAsync();
                if (ok)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowModalError(UserMessageService.FormatUserMessage(ex));
            }
            finally
            {
                SetSaving(false);
            }
        }

        protected virtual Task<bool> OnSaveAsync()
        {
            return Task.FromResult(true);
        }

        protected void ShowModalError(string message)
        {
            ModalErrorLabel.Text = message ?? string.Empty;
            ModalErrorLabel.Visible = !string.IsNullOrWhiteSpace(message);
        }

        protected void ClearModalError()
        {
            ModalErrorLabel.Text = string.Empty;
            ModalErrorLabel.Visible = false;
        }

        private void SetSaving(bool saving)
        {
            SaveButton.Enabled = !saving;
            CancelModalButton.Enabled = !saving;
            if (_saveProgress != null) _saveProgress.Visible = saving;
            Cursor = saving ? Cursors.WaitCursor : Cursors.Default;
        }
    }
}
