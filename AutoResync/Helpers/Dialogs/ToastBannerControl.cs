using System;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Helpers.Dialogs
{
    public enum ToastLevel
    {
        Info,
        Success,
        Warning,
        Error
    }

    /// <summary>
    /// Non-blocking top notification bar embedded inside MainForm.
    /// </summary>
    public sealed class ToastBannerControl : Panel
    {
        private readonly Label _lblMessage;
        private readonly Timer _autoHideTimer;

        public ToastBannerControl()
        {
            Dock = DockStyle.Top;
            Height = 40;
            Visible = false;
            Padding = new Padding(20, 8, 12, 8);

            _lblMessage = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnClose = new Button
            {
                Text = "×",
                Dock = DockStyle.Right,
                Width = 32,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Visible = false;

            Controls.Add(_lblMessage);
            Controls.Add(btnClose);

            _autoHideTimer = new Timer { Interval = 4000 };
            _autoHideTimer.Tick += (s, e) =>
            {
                _autoHideTimer.Stop();
                Visible = false;
            };
        }

        public void ShowToast(string message, ToastLevel level = ToastLevel.Info)
        {
            _autoHideTimer.Stop();
            _lblMessage.Text = message;

            switch (level)
            {
                case ToastLevel.Success:
                    BackColor = AppTheme.Success;
                    break;
                case ToastLevel.Warning:
                    BackColor = AppTheme.Warning;
                    break;
                case ToastLevel.Error:
                    BackColor = AppTheme.Danger;
                    break;
                default:
                    BackColor = AppTheme.Primary;
                    break;
            }

            Visible = true;
            BringToFront();
            _autoHideTimer.Start();
        }
    }
}
