using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Navigation
{
    public sealed class NavItemDefinition
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Icon { get; set; }
    }

    /// <summary>
    /// Responsive, collapsible left navigation sidebar with active indicator,
    /// role-authorized items, tooltips when collapsed, and pinned Logout.
    /// </summary>
    public sealed class SidebarControl : UserControl
    {
        private const int ExpandedWidth = 236;
        private const int CollapsedWidth = 64;

        private readonly Panel _brandPanel;
        private readonly Label _lblBrand;
        private readonly Button _btnToggle;
        private readonly Panel _navScrollPanel;
        private readonly Panel _footerPanel;
        private readonly Button _btnLogout;
        private readonly ToolTip _toolTip;
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, NavItemDefinition> _navItems = new Dictionary<string, NavItemDefinition>(StringComparer.OrdinalIgnoreCase);

        private bool _isCollapsed;
        private string _activeKey;

        public event Action<string> NavigationSelected;
        public event Action LogoutRequested;

        public SidebarControl()
        {
            Dock = DockStyle.Left;
            Width = ExpandedWidth;
            BackColor = AppTheme.Surface;
            Font = AppTheme.BodyFont;
            DoubleBuffered = true;
            _toolTip = new ToolTip();

            Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
                }
            };

            _brandPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 12, 10, 12)
            };
            _brandPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, _brandPanel.Height - 1, _brandPanel.Width, _brandPanel.Height - 1);
                }
            };

            _lblBrand = new Label
            {
                Text = "AutoResync",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = AppTheme.Primary,
                AutoSize = true,
                Location = new Point(14, 16)
            };

            _btnToggle = new Button
            {
                Text = "☰",
                Size = new Size(34, 34),
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.SecondaryText,
                Cursor = Cursors.Hand
            };
            _btnToggle.FlatAppearance.BorderSize = 0;
            _btnToggle.Click += (s, e) => ToggleCollapse();
            _toolTip.SetToolTip(_btnToggle, "Collapse / Expand sidebar");

            _brandPanel.Controls.Add(_lblBrand);
            _brandPanel.Controls.Add(_btnToggle);

            _footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = AppTheme.Surface,
                Padding = new Padding(8, 8, 8, 8)
            };
            _footerPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
                }
            };

            _btnLogout = CreateSidebarButton("⏻", "Sign Out");
            _btnLogout.ForeColor = AppTheme.Danger;
            _btnLogout.Click += (s, e) => LogoutRequested?.Invoke();
            _toolTip.SetToolTip(_btnLogout, "Sign Out");
            _footerPanel.Controls.Add(_btnLogout);

            _navScrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = AppTheme.Surface,
                Padding = new Padding(8, 10, 8, 10)
            };

            Controls.Add(_navScrollPanel);
            Controls.Add(_footerPanel);
            Controls.Add(_brandPanel);
        }

        public void SetNavigationItems(IReadOnlyList<NavItemDefinition> items)
        {
            _navScrollPanel.Controls.Clear();
            _navButtons.Clear();
            _navItems.Clear();

            // Add in reverse order because DockStyle.Top stacks bottom-to-top in WinForms
            for (int i = items.Count - 1; i >= 0; i--)
            {
                NavItemDefinition item = items[i];
                _navItems[item.Key] = item;

                Button btn = CreateSidebarButton(item.Icon, item.Label);
                btn.Tag = item.Key;
                btn.Click += (s, e) =>
                {
                    string key = (string)((Button)s).Tag;
                    SetActiveKey(key);
                    NavigationSelected?.Invoke(key);
                };
                _toolTip.SetToolTip(btn, item.Label);

                _navButtons[item.Key] = btn;
                _navScrollPanel.Controls.Add(btn);
            }
        }

        public void SetActiveKey(string key)
        {
            _activeKey = key;
            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                bool isActive = string.Equals(pair.Key, _activeKey, StringComparison.OrdinalIgnoreCase);
                pair.Value.BackColor = isActive ? Color.FromArgb(235, 243, 253) : AppTheme.Surface;
                pair.Value.ForeColor = isActive ? AppTheme.Primary : AppTheme.MainText;
                pair.Value.Font = isActive
                    ? new Font("Segoe UI", 9.5f, FontStyle.Bold)
                    : AppTheme.BodyFont;
            }
        }

        public void ToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            Width = _isCollapsed ? CollapsedWidth : ExpandedWidth;
            _lblBrand.Visible = !_isCollapsed;

            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                NavItemDefinition item = _navItems[pair.Key];
                pair.Value.Text = _isCollapsed ? item.Icon : ("  " + item.Icon + "   " + item.Label);
                pair.Value.TextAlign = _isCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            }

            _btnLogout.Text = _isCollapsed ? "⏻" : "  ⏻   Sign Out";
            _btnLogout.TextAlign = _isCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            Invalidate();
        }

        private static Button CreateSidebarButton(string icon, string label)
        {
            var btn = new Button
            {
                Text = "  " + icon + "   " + label,
                Dock = DockStyle.Top,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.MainText,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 2, 0, 2)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 246, 252);
            return btn;
        }
    }
}
