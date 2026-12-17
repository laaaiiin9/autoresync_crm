using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace AutoResync.Controls.Shared
{
    public partial class PhoneInputControl : UserControl
    {
        private const string FixedDialCode = "+63";

        public PhoneInputControl()
        {
            InitializeComponent();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string DialCode
        {
            get { return FixedDialCode; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SubscriberDigits
        {
            get
            {
                string raw = txtNumber.Text ?? string.Empty;
                string digits = new string(raw.Where(char.IsDigit).ToArray());
                if (digits.StartsWith("0") && digits.Length >= 10)
                    digits = digits.Substring(1);
                else if (digits.StartsWith("63") && digits.Length == 12)
                    digits = digits.Substring(2);
                return digits;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PhoneNumberE164
        {
            get
            {
                string sub = SubscriberDigits;
                return string.IsNullOrWhiteSpace(sub) ? string.Empty : FixedDialCode + sub;
            }
        }

        public bool IsValid(out string error)
        {
            string sub = SubscriberDigits;
            if (string.IsNullOrWhiteSpace(sub))
            {
                error = "Mobile number is required.";
                return false;
            }
            if (sub.Length != 10)
            {
                error = "Philippine mobile numbers must have 10 digits after +63 (e.g., 917 123 4567).";
                return false;
            }
            error = null;
            return true;
        }

        public void SetPhoneNumber(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                txtNumber.Text = string.Empty;
                return;
            }

            string trimmed = raw.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
            if (trimmed.StartsWith("+63", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(3);
            }

            string digits = new string(trimmed.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("0") && digits.Length >= 10) digits = digits.Substring(1);
            else if (digits.StartsWith("63") && digits.Length == 12) digits = digits.Substring(2);
            txtNumber.Text = digits;
        }

        private void txtNumber_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ' ' && e.KeyChar != '-')
            {
                e.Handled = true;
            }
        }
    }
}
