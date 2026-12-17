using System;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Services.Session;
using AutoResync.Themes;

namespace AutoResync.Controls.Navigation
{
    /// <summary>
    /// Top application header bar displaying page title, breadcrumb, sync status badge,
    /// notifications shortcut, and user profile menu.
    /// </summary>
    public sealed class TopHeaderControl : UserControl
    {
        private readonly Button _btnUserProfile;
        private readonly ContextMenuStrip _profileMenu;

        public event Action LogoutRequested;

        public TopHeaderControl()
        {
            Dock = DockStyle.Top;
            Height = 54;
            BackColor = AppTheme.Surface;
            Font = AppTheme.BodyFont;
            Padding = new Padding(20, 0, 20, 0);

            Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
                }
            };

            var rightPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0, 11, 0, 0),
                BackColor = AppTheme.Surface
            };

            _profileMenu = new ContextMenuStrip();
            _profileMenu.Items.Add(UserSession.Email ?? string.Empty).Enabled = false;
            _profileMenu.Items.Add("Roles: " + string.Join(", ", UserSession.Roles)).Enabled = false;
            _profileMenu.Items.Add(new ToolStripSeparator());
            _profileMenu.Items.Add("Sign Out", null, (s, e) => LogoutRequested?.Invoke());

            string displayName = string.IsNullOrWhiteSpace(UserSession.FullName)
                ? (UserSession.Email ?? "User")
                : UserSession.FullName;

            _btnUserProfile = new Button
            {
                Text = displayName + "  \u25BE",
                AutoSize = true,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Background,
                ForeColor = AppTheme.MainText,
                Padding = new Padding(10, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            _btnUserProfile.FlatAppearance.BorderColor = AppTheme.Border;
            _btnUserProfile.Click += (s, e) =>
            {
                _profileMenu.Show(_btnUserProfile, new Point(0, _btnUserProfile.Height));
            };

            rightPanel.Controls.Add(_btnUserProfile);
            Controls.Add(rightPanel);
        }

        public void SetPageTitle(string pageTitle) { }

        public void SetSyncStatus(bool isOffline, string statusText = null) { }
    }
}
