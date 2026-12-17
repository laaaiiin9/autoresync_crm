using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Base UserControl for every AutoResync module page.
    /// Provides consistent header, async data-loading lifecycle, loading indicator,
    /// and non-blocking error banner with retry.
    /// </summary>
    public class BaseModulePage : UserControl
    {
        protected Panel HeaderPanel { get; private set; }
        protected Label TitleLabel { get; private set; }
        protected Label SubtitleLabel { get; private set; }
        protected Panel BodyPanel { get; private set; }

        private Panel _errorBanner;
        private Label _lblErrorText;
        private Panel _loadingPanel;
        private Label _lblLoading;
        private bool _isLoading;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PageTitle
        {
            get { return TitleLabel.Text; }
            protected set { TitleLabel.Text = value; }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PageSubtitle
        {
            get { return SubtitleLabel.Text; }
            protected set { SubtitleLabel.Text = value; }
        }

        public BaseModulePage(string title, string subtitle)
        {
            Dock = DockStyle.Fill;
            BackColor = AppTheme.Background;
            Font = AppTheme.BodyFont;
            Padding = new Padding(24, 20, 24, 20);
            DoubleBuffered = true;

            BuildChrome(title, subtitle);
        }

        private void BuildChrome(string title, string subtitle)
        {
            HeaderPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = AppTheme.Background
            };

            TitleLabel = new Label
            {
                Text = title,
                Font = AppTheme.HeadingFont,
                ForeColor = AppTheme.MainText,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            SubtitleLabel = new Label
            {
                Text = subtitle,
                Font = AppTheme.BodyFont,
                ForeColor = AppTheme.SecondaryText,
                AutoSize = true,
                Location = new Point(2, 32)
            };

            HeaderPanel.Controls.Add(TitleLabel);
            HeaderPanel.Controls.Add(SubtitleLabel);

            _errorBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.FromArgb(253, 237, 237),
                Padding = new Padding(12, 8, 12, 8),
                Visible = false
            };

            _lblErrorText = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = AppTheme.Danger,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnRetry = new Button
            {
                Text = "Retry",
                Dock = DockStyle.Right,
                Width = 76,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.Danger,
                Cursor = Cursors.Hand
            };
            btnRetry.FlatAppearance.BorderColor = AppTheme.Danger;
            btnRetry.Click += async (s, e) => await RefreshDataAsync();

            _errorBanner.Controls.Add(_lblErrorText);
            _errorBanner.Controls.Add(btnRetry);

            BodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Background
            };

            _loadingPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(247, 249, 252),
                Visible = false
            };

            _lblLoading = new Label
            {
                Text = "Loading data...",
                Font = AppTheme.SubheadingFont,
                ForeColor = AppTheme.SecondaryText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _loadingPanel.Controls.Add(_lblLoading);

            Controls.Add(BodyPanel);
            Controls.Add(_loadingPanel);
            Controls.Add(_errorBanner);
            Controls.Add(HeaderPanel);
        }

        public async Task RefreshDataAsync()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;
            HideError();
            SetLoading(true);

            try
            {
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                SetLoading(false);
                _isLoading = false;
            }
        }

        protected virtual Task LoadDataAsync()
        {
            return Task.CompletedTask;
        }

        protected void SetLoading(bool loading, string message = "Loading data...")
        {
            _lblLoading.Text = message;
            _loadingPanel.Visible = loading;
            if (loading)
            {
                _loadingPanel.BringToFront();
            }
        }

        protected void ShowError(string message)
        {
            _lblErrorText.Text = string.IsNullOrWhiteSpace(message) ? "An error occurred while loading data." : message;
            _errorBanner.Visible = true;
        }

        protected void HideError()
        {
            _errorBanner.Visible = false;
        }
    }
}
