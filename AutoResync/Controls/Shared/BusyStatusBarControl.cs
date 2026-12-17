using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Shared
{
    /// <summary>
    /// Non-blocking bottom status bar with marquee progress indicator and a Cancel button
    /// for long-running async operations (module loads, exports, bulk refreshes).
    /// </summary>
    public sealed class BusyStatusBarControl : UserControl
    {
        private readonly ProgressBar _progressBar;
        private readonly Label _lblStatus;
        private readonly Button _btnCancel;
        private CancellationTokenSource _cts;

        public BusyStatusBarControl()
        {
            Dock = DockStyle.Bottom;
            Height = 36;
            BackColor = Theme.Surface;
            Padding = new Padding(14, 5, 14, 5);
            Visible = false;
            DoubleBuffered = true;

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Left,
                Width = 140,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 28
            };

            _lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Theme.TextPrimary,
                Font = Theme.CaptionBoldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 8, 0),
                Text = "Working..."
            };

            _btnCancel = new Button
            {
                Name = "btnCancelBusyOp",
                Text = "Cancel request",
                AccessibleName = "Cancel current operation",
                Dock = DockStyle.Right,
                Width = 120
            };
            ThemeManager.StyleButton(_btnCancel);
            _btnCancel.Click += (s, e) =>
            {
                if (_cts != null && !_cts.IsCancellationRequested)
                {
                    _lblStatus.Text = "Cancelling...";
                    _btnCancel.Enabled = false;
                    _cts.Cancel();
                }
            };

            Controls.Add(_lblStatus);
            Controls.Add(_btnCancel);
            Controls.Add(_progressBar);
        }

        public CancellationToken BeginOperation(string message, bool cancellable = true)
        {
            EndOperation();
            _cts = new CancellationTokenSource();
            _lblStatus.Text = string.IsNullOrWhiteSpace(message) ? "Working..." : message;
            _btnCancel.Visible = cancellable;
            _btnCancel.Enabled = cancellable;
            Visible = true;
            BringToFront();
            return _cts.Token;
        }

        public void EndOperation()
        {
            Visible = false;
            if (_cts != null)
            {
                _cts.Dispose();
                _cts = null;
            }
        }
    }
}
