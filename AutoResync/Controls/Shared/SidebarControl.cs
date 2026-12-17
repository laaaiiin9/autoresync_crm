using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.Services.Session;
using AutoResync.Themes;

namespace AutoResync.Controls.Shared
{
    public sealed class NavItemDefinition
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Icon { get; set; }
    }

    /// <summary>
    /// Collapsible Navy (#141B2B) navigation sidebar with smooth rounded active/hover pills,
    /// Teal (#5E96A8) active accent indicator, scrollbar-free mouse-wheel scrolling,
    /// and a bottom drop-up account card with initials avatar.
    /// </summary>
    public partial class SidebarControl : UserControl, IThemeable
    {
        private const int ExpandedWidth = 238;
        private const int CollapsedWidth = 64;
        private const int NavItemHeight = 38;
        private const int NavTopPadding = 8;

        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, NavItemDefinition> _navItems = new Dictionary<string, NavItemDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly ContextMenuStrip _accountDropUpMenu = new ContextMenuStrip();
        private readonly Panel _navStack;
        private bool _isCollapsed;
        private bool _footerHovered;
        private string _activeKey;
        private string _hoveredKey;
        private int _scrollOffset;
        private string _userDisplayName = "Account";
        private string _userRoleSummary = string.Empty;

        public event Action<string> NavigationSelected;
        public event Action LogoutRequested;

        public SidebarControl()
        {
            InitializeComponent();
            DoubleBuffered = true;
            Width = ExpandedWidth;

            // Replace native white Win32 scrollbar with clean mouse-wheel scrolling
            pnlNavScroll.AutoScroll = false;
            pnlNavScroll.Padding = new Padding(0);
            ThemeManager.EnableDoubleBuffering(pnlNavScroll);

            _navStack = new Panel
            {
                Location = new Point(0, NavTopPadding),
                Width = ExpandedWidth,
                Height = 10,
                BackColor = Theme.SidebarBackground
            };
            ThemeManager.EnableDoubleBuffering(_navStack);
            pnlNavScroll.Controls.Add(_navStack);
            pnlNavScroll.Resize += (s, e) => LayoutNavStack();
            pnlNavScroll.MouseWheel += OnNavMouseWheel;
            _navStack.MouseWheel += OnNavMouseWheel;

            pnlBrand.Height = 58;
            lblBrand.Location = new Point(36, 17);

            pnlFooter.Height = 68;
            pnlFooter.Padding = new Padding(10, 10, 10, 10);
            btnLogout.Height = 48;
            btnLogout.Text = string.Empty;
            btnLogout.Paint += BtnAccountFooter_Paint;
            btnLogout.MouseEnter += (s, e) => { _footerHovered = true; btnLogout.Invalidate(); };
            btnLogout.MouseLeave += (s, e) => { _footerHovered = false; btnLogout.Invalidate(); };

            _accountDropUpMenu.Renderer = new ModernToolStripRenderer();
            _accountDropUpMenu.ShowImageMargin = false;
            ApplyTheme();
        }

        public void RefreshUserProfile()
        {
            _userDisplayName = string.IsNullOrWhiteSpace(UserSession.FullName)
                ? (UserSession.Email ?? "User")
                : UserSession.FullName;
            _userRoleSummary = UserSession.Roles != null && UserSession.Roles.Count > 0
                ? string.Join(", ", UserSession.Roles)
                : (UserSession.IsPlatformUser ? "SuperAdmin" : "Member");

            toolTipMain.SetToolTip(btnLogout, _userDisplayName + " (" + _userRoleSummary + ")");
            btnLogout.Invalidate();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.SidebarBackground;
            pnlBrand.BackColor = Theme.SidebarBackground;
            pnlNavScroll.BackColor = Theme.SidebarBackground;
            _navStack.BackColor = Theme.SidebarBackground;
            pnlFooter.BackColor = Theme.SidebarBackground;

            lblBrand.ForeColor = Color.White;
            lblBrand.Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold);

            btnToggle.BackColor = Theme.SidebarBackground;
            btnToggle.ForeColor = Theme.SidebarMutedText;
            btnToggle.FlatAppearance.BorderSize = 0;
            btnToggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(27, 39, 60);
            btnToggle.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            btnToggle.Font = new Font(Theme.IconFontFamily, 10.5f, FontStyle.Regular);
            btnToggle.Text = "\uE700";

            btnLogout.BackColor = Theme.SidebarBackground;
            btnLogout.ForeColor = Theme.SidebarText;
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.FlatAppearance.MouseOverBackColor = Theme.SidebarBackground;
            btnLogout.FlatAppearance.MouseDownBackColor = Theme.SidebarBackground;
            btnLogout.Text = string.Empty;

            _accountDropUpMenu.BackColor = Theme.Surface;
            _accountDropUpMenu.ForeColor = Theme.TextPrimary;
            _accountDropUpMenu.Font = Theme.BodyFont;

            SetActiveKey(_activeKey);
            Invalidate(true);
        }

        public void SetNavigationItems(IReadOnlyList<NavItemDefinition> items)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode)
            {
                return;
            }

            _navStack.SuspendLayout();
            try
            {
                _navStack.Controls.Clear();
                _navButtons.Clear();
                _navItems.Clear();
                _scrollOffset = 0;

                int y = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    NavItemDefinition item = items[i];
                    _navItems[item.Key] = item;

                    Button btn = CreateSidebarButton(item);
                    btn.Tag = item.Key;
                    btn.Location = new Point(0, y);
                    btn.Size = new Size(Math.Max(40, pnlNavScroll.ClientSize.Width), NavItemHeight);
                    btn.Click += NavButton_Click;
                    btn.MouseWheel += OnNavMouseWheel;
                    toolTipMain.SetToolTip(btn, item.Label);

                    _navButtons[item.Key] = btn;
                    _navStack.Controls.Add(btn);
                    y += NavItemHeight + 2;
                }

                _navStack.Height = Math.Max(10, y + 6);
                LayoutNavStack();
            }
            finally
            {
                _navStack.ResumeLayout(true);
            }
        }

        private void LayoutNavStack()
        {
            int w = Math.Max(40, pnlNavScroll.ClientSize.Width);
            _navStack.Width = w;
            foreach (Control ctrl in _navStack.Controls)
            {
                ctrl.Width = w;
            }

            int maxScroll = Math.Max(0, (_navStack.Height + NavTopPadding * 2) - pnlNavScroll.ClientSize.Height);
            if (_scrollOffset > maxScroll) _scrollOffset = maxScroll;
            if (_scrollOffset < 0) _scrollOffset = 0;
            _navStack.Top = NavTopPadding - _scrollOffset;
        }

        private void OnNavMouseWheel(object sender, MouseEventArgs e)
        {
            int maxScroll = Math.Max(0, (_navStack.Height + NavTopPadding * 2) - pnlNavScroll.ClientSize.Height);
            if (maxScroll <= 0) return;

            int delta = e.Delta > 0 ? -36 : 36;
            _scrollOffset = Math.Max(0, Math.Min(maxScroll, _scrollOffset + delta));
            _navStack.Top = NavTopPadding - _scrollOffset;
        }

        public void SetActiveKey(string key)
        {
            _activeKey = key;
            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                pair.Value.BackColor = Theme.SidebarBackground;
                pair.Value.Invalidate();
            }
        }

        public void ToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            Width = _isCollapsed ? CollapsedWidth : ExpandedWidth;
            lblBrand.Visible = !_isCollapsed;
            LayoutNavStack();

            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                pair.Value.Invalidate();
            }

            pnlBrand.Invalidate();
            btnLogout.Invalidate();
            Invalidate(true);
        }

        private void NavButton_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            if (btn == null || btn.Tag == null) return;
            string key = btn.Tag.ToString();
            SetActiveKey(key);
            NavigationSelected?.Invoke(key);
        }

        private void btnToggle_Click(object sender, EventArgs e)
        {
            ToggleCollapse();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            RefreshUserProfile();
            _accountDropUpMenu.Items.Clear();

            var emailItem = new ToolStripMenuItem(UserSession.Email ?? _userDisplayName)
            {
                Enabled = false,
                Font = Theme.BodyBoldFont
            };
            var roleItem = new ToolStripMenuItem("Role: " + _userRoleSummary)
            {
                Enabled = false,
                Font = Theme.CaptionFont
            };
            var signOutItem = new ToolStripMenuItem("\u23FB   Sign Out")
            {
                ForeColor = Theme.Danger,
                Font = Theme.BodyBoldFont,
                Padding = new Padding(4, 4, 4, 4)
            };
            signOutItem.Click += (s, args) => LogoutRequested?.Invoke();

            _accountDropUpMenu.Items.Add(emailItem);
            _accountDropUpMenu.Items.Add(roleItem);
            _accountDropUpMenu.Items.Add(new ToolStripSeparator());
            _accountDropUpMenu.Items.Add(signOutItem);
            _accountDropUpMenu.MinimumSize = new Size(Math.Max(212, btnLogout.Width), 0);

            Size preferred = _accountDropUpMenu.GetPreferredSize(Size.Empty);
            _accountDropUpMenu.Show(btnLogout, new Point(0, -preferred.Height - 4));
        }

        private string GetInitials()
        {
            string source = string.IsNullOrWhiteSpace(_userDisplayName) ? "U" : _userDisplayName.Trim();
            string[] parts = source.Split(new[] { ' ', '.', '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
            }
            return source.Length >= 2 ? source.Substring(0, 2).ToUpperInvariant() : source.ToUpperInvariant();
        }

        private void BtnAccountFooter_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bgBrush = new SolidBrush(Theme.SidebarBackground))
            {
                e.Graphics.FillRectangle(bgBrush, btnLogout.ClientRectangle);
            }

            Rectangle pill = new Rectangle(1, 1, Math.Max(1, btnLogout.Width - 3), Math.Max(1, btnLogout.Height - 3));
            Color cardFill = _footerHovered ? Color.FromArgb(31, 45, 68) : Color.FromArgb(24, 34, 54);
            Color cardBorder = _footerHovered ? Color.FromArgb(62, 102, 128) : Color.FromArgb(38, 52, 76);

            using (GraphicsPath path = Theme.CreateRoundedRectPath(pill, 9))
            {
                using (var fill = new SolidBrush(cardFill))
                    e.Graphics.FillPath(fill, path);
                using (var border = new Pen(cardBorder, 1f))
                    e.Graphics.DrawPath(border, path);
            }

            string initials = GetInitials();

            if (_isCollapsed)
            {
                Rectangle compactAvatar = new Rectangle((btnLogout.Width - 28) / 2, (btnLogout.Height - 28) / 2, 28, 28);
                using (var avatarFill = new SolidBrush(Color.FromArgb(30, 107, 126)))
                    e.Graphics.FillEllipse(avatarFill, compactAvatar);
                TextRenderer.DrawText(
                    e.Graphics,
                    initials,
                    Theme.CaptionFont,
                    compactAvatar,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            Rectangle avatar = new Rectangle(10, (btnLogout.Height - 30) / 2, 30, 30);
            using (var avatarFill = new SolidBrush(Color.FromArgb(30, 107, 126)))
            {
                e.Graphics.FillEllipse(avatarFill, avatar);
            }
            TextRenderer.DrawText(
                e.Graphics,
                initials,
                new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                avatar,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int textLeft = 48;
            int textWidth = Math.Max(0, btnLogout.Width - textLeft - 26);
            Rectangle nameRect = new Rectangle(textLeft, 7, textWidth, 18);
            Rectangle roleRect = new Rectangle(textLeft, 25, textWidth, 15);
            TextRenderer.DrawText(
                e.Graphics,
                _userDisplayName,
                Theme.BodyBoldFont,
                nameRect,
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(
                e.Graphics,
                _userRoleSummary,
                Theme.CaptionFont,
                roleRect,
                Color.FromArgb(148, 163, 184),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            Rectangle chevRect = new Rectangle(btnLogout.Width - 24, 0, 18, btnLogout.Height);
            TextRenderer.DrawText(
                e.Graphics,
                "\uE70E",
                new Font(Theme.IconFontFamily, 8f, FontStyle.Regular),
                chevRect,
                Color.FromArgb(148, 163, 184),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void SidebarControl_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Color.FromArgb(30, 41, 59)))
            {
                e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
            }
        }

        private void pnlBrand_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            if (!_isCollapsed)
            {
                // Crisp Teal brand emblem beside "AutoResync"
                Rectangle emblem = new Rectangle(14, 19, 16, 16);
                using (GraphicsPath ep = Theme.CreateRoundedRectPath(emblem, 4))
                using (var eb = new SolidBrush(Theme.Teal))
                {
                    e.Graphics.FillPath(eb, ep);
                }
                using (var dot = new SolidBrush(Theme.Navy))
                {
                    e.Graphics.FillEllipse(dot, 19, 24, 6, 6);
                }
            }

            using (var pen = new Pen(Color.FromArgb(30, 41, 59)))
            {
                e.Graphics.DrawLine(pen, 12, pnlBrand.Height - 1, pnlBrand.Width - 12, pnlBrand.Height - 1);
            }
        }

        private void pnlFooter_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Color.FromArgb(30, 41, 59)))
            {
                e.Graphics.DrawLine(pen, 12, 0, pnlFooter.Width - 12, 0);
            }
        }

        private Button CreateSidebarButton(NavItemDefinition item)
        {
            var btn = new Button
            {
                Text = string.Empty,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.SidebarBackground,
                ForeColor = Theme.SidebarText,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Theme.SidebarBackground;
            btn.FlatAppearance.MouseDownBackColor = Theme.SidebarBackground;
            ThemeManager.EnableDoubleBuffering(btn);

            btn.MouseEnter += (s, e) => { _hoveredKey = item.Key; btn.Invalidate(); };
            btn.MouseLeave += (s, e) =>
            {
                if (string.Equals(_hoveredKey, item.Key, StringComparison.OrdinalIgnoreCase))
                {
                    _hoveredKey = null;
                    btn.Invalidate();
                }
            };

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var clearBg = new SolidBrush(Theme.SidebarBackground))
                {
                    e.Graphics.FillRectangle(clearBg, btn.ClientRectangle);
                }

                bool isActive = string.Equals(item.Key, _activeKey, StringComparison.OrdinalIgnoreCase);
                bool isHovered = !isActive && string.Equals(item.Key, _hoveredKey, StringComparison.OrdinalIgnoreCase);

                int insetX = _isCollapsed ? 8 : 10;
                Rectangle pillRect = new Rectangle(insetX, 2, Math.Max(1, btn.Width - insetX * 2), Math.Max(1, btn.Height - 4));

                if (isActive)
                {
                    using (GraphicsPath pill = Theme.CreateRoundedRectPath(pillRect, 8))
                    {
                        using (var fill = new SolidBrush(Color.FromArgb(29, 53, 73)))
                            e.Graphics.FillPath(fill, pill);
                        using (var border = new Pen(Color.FromArgb(49, 86, 112), 1f))
                            e.Graphics.DrawPath(border, pill);
                    }
                    // Rounded Teal active accent indicator inside left edge of pill
                    Rectangle barRect = new Rectangle(pillRect.Left + 3, pillRect.Top + 7, 3, Math.Max(6, pillRect.Height - 14));
                    using (GraphicsPath barPath = Theme.CreateRoundedRectPath(barRect, 2))
                    using (var accentBrush = new SolidBrush(Theme.Teal))
                    {
                        e.Graphics.FillPath(accentBrush, barPath);
                    }
                }
                else if (isHovered)
                {
                    using (GraphicsPath pill = Theme.CreateRoundedRectPath(pillRect, 8))
                    using (var fill = new SolidBrush(Color.FromArgb(26, 37, 57)))
                    {
                        e.Graphics.FillPath(fill, pill);
                    }
                }

                Color iconColor = isActive
                    ? Color.FromArgb(125, 198, 214)
                    : (isHovered ? Theme.Mint : Color.FromArgb(143, 163, 184));
                Color textColor = isActive
                    ? Color.White
                    : (isHovered ? Color.FromArgb(235, 245, 242) : Color.FromArgb(203, 213, 225));

                if (_isCollapsed)
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        item.Icon ?? "\uE80F",
                        Theme.IconFont,
                        btn.ClientRectangle,
                        iconColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    Rectangle iconRect = new Rectangle(pillRect.Left + 12, 0, 22, btn.Height);
                    TextRenderer.DrawText(
                        e.Graphics,
                        item.Icon ?? "\uE80F",
                        Theme.IconFont,
                        iconRect,
                        iconColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                    Rectangle labelRect = new Rectangle(pillRect.Left + 42, 0, Math.Max(0, pillRect.Width - 52), btn.Height);
                    TextRenderer.DrawText(
                        e.Graphics,
                        item.Label,
                        isActive ? Theme.BodyBoldFont : Theme.BodyFont,
                        labelRect,
                        textColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            };

            return btn;
        }
    }
}
