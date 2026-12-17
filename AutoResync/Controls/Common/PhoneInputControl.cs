using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Standard two-part Philippine mobile phone input with a fixed PH (+63) prefix badge
    /// paired with normalized E.164 output (e.g. +639171234567).
    /// </summary>
    public sealed class PhoneInputControl : UserControl
    {
        private const string FixedDialCode = "+63";
        private readonly Label _lblPrefix;
        private readonly TextBox _txtNumber;

        public PhoneInputControl()
        {
            Height = 28;
            Width = 360;
            BackColor = Color.Transparent;

            _lblPrefix = new Label
            {
                Location = new Point(0, 0),
                Size = new Size(78, 26),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = AppTheme.MainText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Text = "PH +63",
                TextAlign = ContentAlignment.MiddleCenter
            };

            _txtNumber = new TextBox
            {
                Location = new Point(82, 0),
                Width = Width - 82,
                Height = 26,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                Font = AppTheme.BodyFont,
                MaxLength = 15
            };
#if NET
            _txtNumber.PlaceholderText = "917 123 4567";
#endif
            _txtNumber.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ' ' && e.KeyChar != '-')
                {
                    e.Handled = true;
                }
            };

            Controls.Add(_lblPrefix);
            Controls.Add(_txtNumber);
        }

        public string DialCode
        {
            get { return FixedDialCode; }
        }

        public string SubscriberDigits
        {
            get
            {
                string raw = _txtNumber.Text ?? string.Empty;
                string digits = new string(raw.Where(char.IsDigit).ToArray());
                if (digits.StartsWith("0") && digits.Length >= 10)
                    digits = digits.Substring(1);
                else if (digits.StartsWith("63") && digits.Length == 12)
                    digits = digits.Substring(2);
                return digits;
            }
        }

        public string PhoneNumberE164
        {
            get
            {
                string sub = SubscriberDigits;
                return string.IsNullOrWhiteSpace(sub) ? string.Empty : FixedDialCode + sub;
            }
        }

        public bool HasValue
        {
            get { return !string.IsNullOrWhiteSpace(SubscriberDigits); }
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
                _txtNumber.Text = string.Empty;
                return;
            }

            string trimmed = raw.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
            if (trimmed.StartsWith("+63", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(3);
            }

            string digits = new string(trimmed.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("0") && digits.Length >= 10)
                digits = digits.Substring(1);
            else if (digits.StartsWith("63") && digits.Length == 12)
                digits = digits.Substring(2);
            _txtNumber.Text = digits;
        }
    }
}
