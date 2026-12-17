using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Services.Session;
using AutoResync.Themes;

namespace AutoResync.Controls.Shared
{
    public partial class TopHeaderControl : UserControl, IThemeable
    {
        public event Action LogoutRequested;

        public TopHeaderControl()
        {
            InitializeComponent();
            DoubleBuffered = true;
            btnUserProfile.Visible = false;
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.Surface;
            ForeColor = Theme.TextPrimary;

            btnUserProfile.BackColor = Theme.Surface;
            btnUserProfile.ForeColor = Theme.TextPrimary;
            btnUserProfile.Font = Theme.BodyBoldFont;
            btnUserProfile.FlatAppearance.BorderSize = 1;
            btnUserProfile.FlatAppearance.BorderColor = Theme.Border;
            btnUserProfile.FlatAppearance.MouseOverBackColor = Theme.SurfaceHover;

            profileMenu.Renderer = new ModernToolStripRenderer();
            profileMenu.BackColor = Theme.Surface;
            profileMenu.ForeColor = Theme.TextPrimary;
            Invalidate();
        }

        private void TopHeaderControl_Load(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode)
            {
                return;
            }

            RefreshUserProfile();
        }

        public void RefreshUserProfile()
        {
            profileMenu.Items.Clear();
            ToolStripItem emailItem = profileMenu.Items.Add(UserSession.Email ?? string.Empty);
            emailItem.Enabled = false;
            ToolStripItem rolesItem = profileMenu.Items.Add("Roles: " + string.Join(", ", UserSession.Roles));
            rolesItem.Enabled = false;
            profileMenu.Items.Add(new ToolStripSeparator());
            profileMenu.Items.Add("Sign Out", null, SignOutMenuItem_Click);

            string displayName = string.IsNullOrWhiteSpace(UserSession.FullName)
                ? (UserSession.Email ?? "User")
                : UserSession.FullName;

            btnUserProfile.Text = displayName + "  \u25BE";
        }

        private void SignOutMenuItem_Click(object sender, EventArgs e)
        {
            LogoutRequested?.Invoke();
        }

        private void btnUserProfile_Click(object sender, EventArgs e)
        {
            RefreshUserProfile();
            profileMenu.Show(btnUserProfile, new Point(0, btnUserProfile.Height));
        }

        private void TopHeaderControl_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Theme.Border))
            {
                e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
        }
    }
}
