using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Industry-standard separated address input (Street Address, City/Municipality,
    /// Province/Region, Postal Code) that composes/parses cleanly for backend storage.
    /// </summary>
    public sealed class AddressInputControl : UserControl
    {
        private readonly TextBox _txtStreet;
        private readonly TextBox _txtCity;
        private readonly TextBox _txtRegion;
        private readonly TextBox _txtPostal;

        public AddressInputControl()
        {
            Width = 420;
            Height = 104;
            BackColor = Color.Transparent;

            var lblStreet = new Label
            {
                Text = "Street Address / Building",
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = AppTheme.SecondaryText,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            _txtStreet = new TextBox
            {
                Location = new Point(0, 16),
                Width = Width,
                Height = 26,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont
            };

            var lblCity = new Label
            {
                Text = "City / Municipality",
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = AppTheme.SecondaryText,
                AutoSize = true,
                Location = new Point(0, 50)
            };
            _txtCity = new TextBox
            {
                Location = new Point(0, 66),
                Width = 152,
                Height = 26,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont
            };

            var lblRegion = new Label
            {
                Text = "Province / Region",
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = AppTheme.SecondaryText,
                AutoSize = true,
                Location = new Point(160, 50)
            };
            _txtRegion = new TextBox
            {
                Location = new Point(160, 66),
                Width = 156,
                Height = 26,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont
            };

            var lblPostal = new Label
            {
                Text = "Postal Code",
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = AppTheme.SecondaryText,
                AutoSize = true,
                Location = new Point(324, 50)
            };
            _txtPostal = new TextBox
            {
                Location = new Point(324, 66),
                Width = 96,
                Height = 26,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont,
                MaxLength = 10
            };

            Controls.Add(lblStreet);
            Controls.Add(_txtStreet);
            Controls.Add(lblCity);
            Controls.Add(_txtCity);
            Controls.Add(lblRegion);
            Controls.Add(_txtRegion);
            Controls.Add(lblPostal);
            Controls.Add(_txtPostal);

            Resize += (s, e) => LayoutSecondRow();
        }

        private void LayoutSecondRow()
        {
            int gap = 8;
            int postalW = 86;
            int rem = Math.Max(160, Width - postalW - (gap * 2));
            int cityW = rem / 2;
            int regionW = rem - cityW;

            _txtCity.Left = 0;
            _txtCity.Width = cityW;

            _txtRegion.Left = cityW + gap;
            _txtRegion.Width = regionW;

            _txtPostal.Left = _txtRegion.Right + gap;
            _txtPostal.Width = postalW;

            // Keep labels aligned above each box
            foreach (Control c in Controls)
            {
                var lbl = c as Label;
                if (lbl == null) continue;
                if (lbl.Text.StartsWith("Province")) lbl.Left = _txtRegion.Left;
                else if (lbl.Text.StartsWith("Postal")) lbl.Left = _txtPostal.Left;
            }
        }

        public string ComposedAddress
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(_txtStreet.Text)) parts.Add(_txtStreet.Text.Trim());
                if (!string.IsNullOrWhiteSpace(_txtCity.Text)) parts.Add(_txtCity.Text.Trim());
                if (!string.IsNullOrWhiteSpace(_txtRegion.Text)) parts.Add(_txtRegion.Text.Trim());
                if (!string.IsNullOrWhiteSpace(_txtPostal.Text)) parts.Add(_txtPostal.Text.Trim());
                return string.Join(", ", parts);
            }
        }

        public bool IsValid(bool required, out string error)
        {
            bool anyFilled = !string.IsNullOrWhiteSpace(_txtStreet.Text) ||
                             !string.IsNullOrWhiteSpace(_txtCity.Text) ||
                             !string.IsNullOrWhiteSpace(_txtRegion.Text) ||
                             !string.IsNullOrWhiteSpace(_txtPostal.Text);

            if (!required && !anyFilled)
            {
                error = null;
                return true;
            }

            if (string.IsNullOrWhiteSpace(_txtStreet.Text) ||
                string.IsNullOrWhiteSpace(_txtCity.Text) ||
                string.IsNullOrWhiteSpace(_txtRegion.Text))
            {
                error = "Please complete Street Address, City/Municipality, and Province/Region.";
                return false;
            }

            error = null;
            return true;
        }

        public void SetAddress(string raw)
        {
            _txtStreet.Text = string.Empty;
            _txtCity.Text = string.Empty;
            _txtRegion.Text = string.Empty;
            _txtPostal.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(raw)) return;

            string[] parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToArray();

            if (parts.Length == 1)
            {
                _txtStreet.Text = parts[0];
            }
            else if (parts.Length == 2)
            {
                _txtStreet.Text = parts[0];
                _txtCity.Text = parts[1];
            }
            else if (parts.Length == 3)
            {
                _txtStreet.Text = parts[0];
                _txtCity.Text = parts[1];
                _txtRegion.Text = parts[2];
            }
            else if (parts.Length >= 4)
            {
                _txtStreet.Text = string.Join(", ", parts.Take(parts.Length - 3));
                _txtCity.Text = parts[parts.Length - 3];
                _txtRegion.Text = parts[parts.Length - 2];
                _txtPostal.Text = parts[parts.Length - 1];
            }
        }
    }
}
