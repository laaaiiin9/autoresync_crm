using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Reusable form field control matching the AutoResync dialog foundation:
    /// - Label + red required mark (*)
    /// - Rounded input box (#94A3B8 border, #1D4ED8 on focus, #B91C1C on error)
    /// - Optional helper text or secondary control slot (e.g. "No expiry" checkbox)
    /// - Dedicated wrapped error row (never clipped or overlapping).
    /// </summary>
    public sealed class FormField : UserControl
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int EM_SETCUEBANNER = 0x1501;

        private readonly TableLayoutPanel _layout;
        private readonly Panel _labelRow;
        private readonly Panel _inputFrame;
        private readonly Label _lblHelper;
        private readonly Label _lblError;
        private readonly string _labelText;
        private readonly bool _isRequired;

        private Control _inputControl;
        private bool _isFocused;
        private bool _hasError;
        private bool _userEdited;
        private bool _usesNativeFrame;
        private Func<string> _validator;

        public Control InputControl => _inputControl;
        public bool HasError => _hasError;

        public FormField(
            string label,
            Control inputControl,
            bool required = false,
            string placeholder = null,
            string helperText = null,
            Control extraBelowInput = null,
            int inputHeight = 40)
        {
            _labelText = label ?? string.Empty;
            _isRequired = required;
            _inputControl = inputControl;

            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Dock = DockStyle.Fill;
            BackColor = Color.Transparent;
            Margin = new Padding(0, 0, 0, Theme.FieldSpacing);
            Tag = "NoTheme";

            _layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // Row 0: Label + red '*' (painted cleanly inside full ClientRectangle with zero clipping)
            _labelRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 24,
                MinimumSize = new Size(0, 24),
                Margin = new Padding(0, 0, 0, 4),
                BackColor = Color.Transparent
            };
            _labelRow.Paint += LabelRow_Paint;

            // Row 1: Input Frame (native DateTimePicker & composite controls render cleanly without a double-box container)
            _usesNativeFrame = inputControl is DateTimePicker ||
                               inputControl is SearchableDropdown ||
                               inputControl is PhoneInputControl ||
                               inputControl is AddressInputControl;

            int resolvedHeight = inputHeight;
            if (inputControl is DateTimePicker)
                resolvedHeight = 32;
            else if (inputControl is SearchableDropdown)
                resolvedHeight = 34;
            else if (inputControl is ComboBox)
                resolvedHeight = Math.Max(inputHeight, 44);

            _inputFrame = new Panel
            {
                Dock = DockStyle.Top,
                Height = resolvedHeight,
                MinimumSize = new Size(0, resolvedHeight),
                BackColor = _usesNativeFrame ? Color.Transparent : Color.White,
                Padding = _usesNativeFrame ? new Padding(0) : new Padding(10, 8, 10, 8),
                Margin = new Padding(0)
            };
            _inputFrame.Paint += InputFrame_Paint;

            ConfigureHostedInput(inputControl, placeholder);
            _inputFrame.Controls.Add(inputControl);

            // Row 2: Optional helper text
            _lblHelper = new Label
            {
                Text = helperText ?? string.Empty,
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogTextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 0),
                Visible = !string.IsNullOrWhiteSpace(helperText)
            };

            // Row 3: Dedicated Error Row
            _lblError = new Label
            {
                Font = Theme.DialogHelperFont,
                ForeColor = Theme.DialogError,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 0),
                Visible = false
            };

            int r = 0;
            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _layout.Controls.Add(_labelRow, 0, r++);

            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _layout.Controls.Add(_inputFrame, 0, r++);

            if (extraBelowInput != null)
            {
                extraBelowInput.Margin = new Padding(0, 6, 0, 0);
                _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _layout.Controls.Add(extraBelowInput, 0, r++);
            }

            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _layout.Controls.Add(_lblHelper, 0, r++);

            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _layout.Controls.Add(_lblError, 0, r++);

            Controls.Add(_layout);

            SizeChanged += (s, e) =>
            {
                int wrapW = Math.Max(120, Width - 4);
                _lblError.MaximumSize = new Size(wrapW, 0);
                _lblHelper.MaximumSize = new Size(wrapW, 0);
            };
        }

        private void ConfigureHostedInput(Control ctrl, string placeholder)
        {
            if (ctrl == null) return;
            ctrl.AccessibleName = _labelText;
            ctrl.Font = Theme.DialogInputFont;
            ctrl.ForeColor = Theme.DialogTextPrimary;
            ctrl.Dock = DockStyle.Fill;
            ctrl.Tag = "NoTheme";

            if (ctrl is TextBox tb)
            {
                tb.BorderStyle = BorderStyle.None;
                tb.BackColor = Color.White;
                tb.TextChanged += (s, e) => { _userEdited = true; if (_hasError) ClearError(); };
                if (!string.IsNullOrWhiteSpace(placeholder))
                {
                    ApplyCueBanner(tb, placeholder);
                    tb.HandleCreated += (s, e) => ApplyCueBanner(tb, placeholder);
                }
            }
            else if (ctrl is NumericUpDown nud)
            {
                nud.BorderStyle = BorderStyle.None;
                nud.BackColor = Color.White;
                nud.ValueChanged += (s, e) => { _userEdited = true; if (_hasError) ClearError(); };
            }
            else if (ctrl is ComboBox cb)
            {
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = Color.White;
                cb.SelectedIndexChanged += (s, e) => { if (_hasError) ClearError(); };
                cb.TextChanged += (s, e) => { if (_hasError) ClearError(); };
                _inputFrame.Padding = new Padding(6, 4, 6, 4);
            }
            else if (ctrl is DateTimePicker dtp)
            {
                dtp.CalendarMonthBackground = Color.White;
                dtp.CalendarTitleBackColor = Theme.DialogHeaderBg;
                dtp.CalendarTitleForeColor = Color.White;
                dtp.ValueChanged += (s, e) => { if (_hasError) ClearError(); };
            }
            else if (ctrl is SearchableDropdown dd)
            {
                dd.SelectedItemChanged += (s, e) => { if (_hasError) ClearError(); };
            }

            ctrl.Enter += (s, e) => { _isFocused = true; _inputFrame.Invalidate(); };
            ctrl.Leave += (s, e) =>
            {
                _isFocused = false;
                _inputFrame.Invalidate();
                // Never flash validation errors when opening a dropdown/picker before the user submits
                if ((ctrl is TextBox || ctrl is NumericUpDown) && (_userEdited || _hasError))
                {
                    ValidateField();
                }
            };
            ctrl.EnabledChanged += (s, e) =>
            {
                if (!_usesNativeFrame)
                {
                    _inputFrame.BackColor = ctrl.Enabled ? Color.White : Theme.DialogInfoStripBg;
                    if (ctrl is TextBox t) t.BackColor = _inputFrame.BackColor;
                    else if (ctrl is NumericUpDown n) n.BackColor = _inputFrame.BackColor;
                }
                _inputFrame.Invalidate();
            };
        }

        private static void ApplyCueBanner(TextBox tb, string placeholder)
        {
            if (tb == null || tb.IsDisposed || !tb.IsHandleCreated) return;
            try
            {
                SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, placeholder);
            }
            catch { }
        }

        public void SetValidator(Func<string> validator)
        {
            _validator = validator;
        }

        public bool ValidateField()
        {
            if (_validator == null) return true;
            string error = _validator();
            SetError(error);
            return string.IsNullOrWhiteSpace(error);
        }

        public void SetError(string message)
        {
            _hasError = !string.IsNullOrWhiteSpace(message);
            _lblError.Text = _hasError ? ("\u26A0 " + message) : string.Empty;
            _lblError.Visible = _hasError;
            _inputFrame.Invalidate();
        }

        public void ClearError()
        {
            SetError(null);
        }

        public void FocusInput()
        {
            if (_inputControl != null && !_inputControl.IsDisposed && _inputControl.CanFocus)
            {
                _inputControl.Focus();
            }
        }

        private void LabelRow_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            Rectangle fullRect = new Rectangle(0, 0, _labelRow.Width, _labelRow.Height);
            Size labelSize = TextRenderer.MeasureText(e.Graphics, _labelText, Theme.DialogLabelFont, fullRect.Size, flags);
            TextRenderer.DrawText(e.Graphics, _labelText, Theme.DialogLabelFont, fullRect, Theme.DialogTextPrimary, flags);

            if (_isRequired)
            {
                Rectangle starRect = new Rectangle(labelSize.Width + 2, 0, Math.Max(16, _labelRow.Width - labelSize.Width - 2), _labelRow.Height);
                TextRenderer.DrawText(e.Graphics, "*", Theme.DialogLabelFont, starRect, Theme.DialogError, flags);
            }
        }

        private void InputFrame_Paint(object sender, PaintEventArgs e)
        {
            if (_usesNativeFrame)
            {
                if (_hasError)
                {
                    using (var errPen = new Pen(Theme.DialogError, 2f))
                        e.Graphics.DrawLine(errPen, 0, _inputFrame.Height - 1, _inputFrame.Width, _inputFrame.Height - 1);
                }
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, _inputFrame.Width - 1, _inputFrame.Height - 1);
            Color borderColor = _hasError
                ? Theme.DialogError
                : (_isFocused ? Theme.DialogPrimary : Theme.DialogInputBorder);
            float borderWidth = (_isFocused || _hasError) ? 1.5f : 1f;

            using (GraphicsPath path = Theme.CreateRoundedRectPath(rect, 6))
            {
                using (var fill = new SolidBrush(_inputFrame.BackColor))
                    e.Graphics.FillPath(fill, path);
                using (var pen = new Pen(borderColor, borderWidth))
                    e.Graphics.DrawPath(pen, path);
            }
        }
    }
}
