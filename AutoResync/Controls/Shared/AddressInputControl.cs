using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace AutoResync.Controls.Shared
{
    public partial class AddressInputControl : UserControl
    {
        public AddressInputControl()
        {
            InitializeComponent();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ComposedAddress
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(txtStreet.Text)) parts.Add(txtStreet.Text.Trim());
                if (!string.IsNullOrWhiteSpace(txtCity.Text)) parts.Add(txtCity.Text.Trim());
                if (!string.IsNullOrWhiteSpace(txtRegion.Text)) parts.Add(txtRegion.Text.Trim());
                if (!string.IsNullOrWhiteSpace(txtPostal.Text)) parts.Add(txtPostal.Text.Trim());
                return string.Join(", ", parts);
            }
        }

        public bool IsValid(bool required, out string error)
        {
            bool anyFilled = !string.IsNullOrWhiteSpace(txtStreet.Text) ||
                             !string.IsNullOrWhiteSpace(txtCity.Text) ||
                             !string.IsNullOrWhiteSpace(txtRegion.Text) ||
                             !string.IsNullOrWhiteSpace(txtPostal.Text);

            if (!required && !anyFilled)
            {
                error = null;
                return true;
            }

            if (string.IsNullOrWhiteSpace(txtStreet.Text) ||
                string.IsNullOrWhiteSpace(txtCity.Text) ||
                string.IsNullOrWhiteSpace(txtRegion.Text))
            {
                error = "Please complete Street Address, City/Municipality, and Province/Region.";
                return false;
            }

            error = null;
            return true;
        }

        public void SetAddress(string raw)
        {
            txtStreet.Text = string.Empty;
            txtCity.Text = string.Empty;
            txtRegion.Text = string.Empty;
            txtPostal.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(raw)) return;

            string[] parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToArray();

            if (parts.Length == 1)
            {
                txtStreet.Text = parts[0];
            }
            else if (parts.Length == 2)
            {
                txtStreet.Text = parts[0];
                txtCity.Text = parts[1];
            }
            else if (parts.Length == 3)
            {
                txtStreet.Text = parts[0];
                txtCity.Text = parts[1];
                txtRegion.Text = parts[2];
            }
            else if (parts.Length >= 4)
            {
                txtStreet.Text = string.Join(", ", parts.Take(parts.Length - 3));
                txtCity.Text = parts[parts.Length - 3];
                txtRegion.Text = parts[parts.Length - 2];
                txtPostal.Text = parts[parts.Length - 1];
            }
        }
    }
}
