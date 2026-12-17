using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AutoResync.Controls.Modals;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Searchable Dropdown control for large datasets: limits visible rows (max 8) inside a
    /// scrollable dropdown popup with a dedicated live search box.
    /// </summary>
    public sealed class SearchableDropdown : UserControl
    {
        private const int MaxVisibleItems = 8;

        private readonly Button _btnTrigger;
        private readonly ToolStripDropDown _popup;
        private readonly Panel _popupPanel;
        private readonly TextBox _txtSearch;
        private readonly Label _lblMatchInfo;
        private readonly ListBox _listBox;

        private List<LookupItem> _allItems = new List<LookupItem>();
        private LookupItem _selectedItem;

        public event EventHandler SelectedItemChanged;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LookupItem SelectedItem
        {
            get { return _selectedItem; }
            set
            {
                _selectedItem = value;
                UpdateTriggerText();
                SelectedItemChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string SelectedValue
        {
            get { return _selectedItem != null ? _selectedItem.Value : string.Empty; }
        }

        public SearchableDropdown()
        {
            Height = 30;
            Width = 360;
            BackColor = AppTheme.Surface;

            _btnTrigger = new Button
            {
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.MainText,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 22, 0),
                Text = "Select an option...",
                Cursor = Cursors.Hand,
                Font = AppTheme.BodyFont
            };
            _btnTrigger.FlatAppearance.BorderColor = AppTheme.Border;
            _btnTrigger.Paint += (s, e) =>
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    "\u25BE",
                    new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    new Rectangle(_btnTrigger.Width - 22, 0, 20, _btnTrigger.Height),
                    AppTheme.SecondaryText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            _btnTrigger.Click += (s, e) => TogglePopup();
            Controls.Add(_btnTrigger);

            _popupPanel = new Panel
            {
                Size = new Size(360, 248),
                BackColor = AppTheme.Surface,
                Padding = new Padding(6)
            };

            _txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont
            };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();
            _txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Down && _listBox.Items.Count > 0)
                {
                    _listBox.Focus();
                    if (_listBox.SelectedIndex < 0) _listBox.SelectedIndex = 0;
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Enter && _listBox.Items.Count > 0)
                {
                    SelectCurrentListItem();
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    _popup.Close();
                }
            };

            _lblMatchInfo = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = AppTheme.SecondaryText,
                Text = "Type to search...",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _listBox = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont,
                IntegralHeight = false,
                ItemHeight = 24
            };
            _listBox.Click += (s, e) => SelectCurrentListItem();
            _listBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    SelectCurrentListItem();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    _popup.Close();
                }
            };

            _popupPanel.Controls.Add(_listBox);
            _popupPanel.Controls.Add(_lblMatchInfo);
            _popupPanel.Controls.Add(_txtSearch);

            var host = new ToolStripControlHost(_popupPanel)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false
            };

            _popup = new ToolStripDropDown
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = true
            };
            _popup.Items.Add(host);
        }

        public void SetItems(IEnumerable<LookupItem> items, string initialValue = null, bool selectFirstIfRequired = false)
        {
            _allItems = items != null ? items.ToList() : new List<LookupItem>();

            if (!string.IsNullOrWhiteSpace(initialValue))
            {
                _selectedItem = _allItems.FirstOrDefault(
                    x => string.Equals(x.Value, initialValue, StringComparison.OrdinalIgnoreCase));
            }
            else if (selectFirstIfRequired && _allItems.Count > 0)
            {
                _selectedItem = _allItems[0];
            }
            else
            {
                _selectedItem = null;
            }

            UpdateTriggerText();
        }

        private void TogglePopup()
        {
            if (_popup.Visible)
            {
                _popup.Close();
                return;
            }

            int popupWidth = Math.Max(Width, 280);
            int visibleRows = Math.Min(Math.Max(_allItems.Count, 1), MaxVisibleItems);
            int popupHeight = 62 + (visibleRows * 24);
            _popupPanel.Size = new Size(popupWidth, Math.Min(popupHeight, 260));
            ((ToolStripControlHost)_popup.Items[0]).Size = _popupPanel.Size;

            _txtSearch.Text = string.Empty;
            ApplyFilter();

            _popup.Show(this, new Point(0, Height));
            _txtSearch.Focus();
        }

        private void ApplyFilter()
        {
            string q = (_txtSearch.Text ?? string.Empty).Trim();
            List<LookupItem> filtered = string.IsNullOrEmpty(q)
                ? _allItems
                : _allItems.Where(i => (i.Label ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            foreach (LookupItem item in filtered)
            {
                _listBox.Items.Add(item);
            }
            _listBox.EndUpdate();

            if (_selectedItem != null)
            {
                int idx = filtered.FindIndex(x => string.Equals(x.Value, _selectedItem.Value, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0) _listBox.SelectedIndex = idx;
            }
            else if (_listBox.Items.Count > 0)
            {
                _listBox.SelectedIndex = 0;
            }

            _lblMatchInfo.Text = filtered.Count == _allItems.Count
                ? string.Format("{0} item(s) - showing up to {1} visible rows", filtered.Count, MaxVisibleItems)
                : string.Format("Found {0} of {1} item(s)", filtered.Count, _allItems.Count);
        }

        private void SelectCurrentListItem()
        {
            LookupItem item = _listBox.SelectedItem as LookupItem;
            if (item != null)
            {
                SelectedItem = item;
                _popup.Close();
            }
        }

        private void UpdateTriggerText()
        {
            if (_selectedItem != null)
            {
                _btnTrigger.Text = _selectedItem.Label ?? _selectedItem.Value;
                _btnTrigger.ForeColor = AppTheme.MainText;
            }
            else
            {
                _btnTrigger.Text = "Select an option...";
                _btnTrigger.ForeColor = AppTheme.SecondaryText;
            }
        }
    }
}
