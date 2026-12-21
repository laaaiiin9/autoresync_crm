using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Services.Api;
using AutoResync.Services.Validation;
using AutoResync.Themes;

namespace AutoResync.Controls.Modals
{
    public sealed class LookupItem
    {
        public string Value { get; set; }
        public string Label { get; set; }

        public override string ToString()
        {
            return Label ?? string.Empty;
        }
    }

    public sealed class ModalFieldSpec
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string InitialValue { get; set; }
        public bool Required { get; set; }
        public bool IsPassword { get; set; }
        public bool IsMultiline { get; set; }
        public bool IsCheckBox { get; set; }
        public bool InitialChecked { get; set; }
        public bool IsPhone { get; set; }
        public bool IsAddress { get; set; }
        public bool IsDate { get; set; }
        public bool IsDateOptional { get; set; }
        public bool IsReadOnly { get; set; }
        public string[] Options { get; set; }
        public List<LookupItem> LookupOptions { get; set; }
    }

    /// <summary>
    /// Shared Create/Edit dialog built on BaseDialog + FormField + FormValidator.
    /// Automatically provides #15192B header, 24px-padded scrollable white body, 16px field spacing,
    /// inline red validation, field-exit checks, unsaved-changes guard, and server 422 field error mapping.
    /// </summary>
    public sealed class SimpleFormModal : BaseDialog
    {
        private readonly List<ModalFieldSpec> _specs;
        private readonly Func<Dictionary<string, string>, Task> _onSubmit;
        private readonly Dictionary<string, Control> _inputs = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, FormField> _fields = new Dictionary<string, FormField>(StringComparer.OrdinalIgnoreCase);
        private readonly FormValidator _validator = new FormValidator();
        private Control _firstInput;

        public SimpleFormModal(
            string title,
            string saveButtonText,
            List<ModalFieldSpec> specs,
            Func<Dictionary<string, string>, Task> onSubmit,
            int width = 560,
            int height = 560)
            : base(title, saveButtonText, null, Math.Max(width, 540), Math.Max(height, 420))
        {
            _specs = specs ?? new List<ModalFieldSpec>();
            _onSubmit = onSubmit;
            BuildFields();
            ClearDirty();
            Shown += (s, e) =>
            {
                if (_firstInput != null && !_firstInput.IsDisposed && _firstInput.CanFocus)
                    _firstInput.Focus();
            };
        }

        private void BuildFields()
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int row = 0;
            foreach (ModalFieldSpec spec in _specs)
            {
                if (spec.IsCheckBox)
                {
                    var chk = new CheckBox
                    {
                        Text = spec.Label,
                        AccessibleName = spec.Label,
                        Checked = spec.InitialChecked,
                        Font = Theme.DialogInputFont,
                        ForeColor = Theme.DialogTextPrimary,
                        AutoSize = true,
                        Margin = new Padding(0, 4, 0, Theme.FieldSpacing)
                    };
                    chk.CheckedChanged += (s, e) => MarkDirty();
                    table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    table.Controls.Add(chk, 0, row++);
                    _inputs[spec.Key] = chk;
                    if (_firstInput == null) _firstInput = chk;
                    continue;
                }

                Control inputControl;
                int frameHeight = 40;
                ModalFieldSpec specCap = spec;

                if (spec.LookupOptions != null)
                {
                    var dd = new SearchableDropdown();
                    dd.SetItems(spec.LookupOptions, spec.InitialValue, spec.Required);
                    dd.SelectedItemChanged += (s, e) => MarkDirty();
                    inputControl = dd;
                    frameHeight = 42;
                }
                else if (spec.Options != null && spec.Options.Length > 0)
                {
                    var cbo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    cbo.Items.AddRange(spec.Options);
                    if (!string.IsNullOrWhiteSpace(spec.InitialValue))
                    {
                        string target = spec.InitialValue.Trim();
                        int idx = -1;
                        for (int i = 0; i < spec.Options.Length; i++)
                        {
                            string opt = spec.Options[i] ?? string.Empty;
                            if (string.Equals(opt, target, StringComparison.OrdinalIgnoreCase) ||
                                opt.EndsWith("- " + target, StringComparison.OrdinalIgnoreCase))
                            {
                                idx = i;
                                break;
                            }
                        }
                        cbo.SelectedIndex = idx >= 0 ? idx : 0;
                    }
                    else
                    {
                        cbo.SelectedIndex = 0;
                    }
                    cbo.SelectedIndexChanged += (s, e) => MarkDirty();
                    inputControl = cbo;
                    frameHeight = 44;
                }
                else if (spec.IsPhone || IsPhoneKey(spec.Key))
                {
                    var phone = new PhoneInputControl();
                    phone.SetPhoneNumber(spec.InitialValue);
                    inputControl = phone;
                    frameHeight = 46;
                }
                else if (spec.IsDate)
                {
                    var dtp = new DateTimePicker
                    {
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "MMMM dd, yyyy",
                        ShowCheckBox = spec.IsDateOptional,
                        Font = Theme.DialogInputFont
                    };
                    DateTime parsedDate;
                    if (!string.IsNullOrWhiteSpace(spec.InitialValue) && DateTime.TryParse(spec.InitialValue, out parsedDate))
                    {
                        dtp.Value = parsedDate;
                        if (spec.IsDateOptional) dtp.Checked = true;
                    }
                    else
                    {
                        dtp.Value = DateTime.Today;
                        if (spec.IsDateOptional) dtp.Checked = false;
                    }
                    dtp.ValueChanged += (s, e) => MarkDirty();
                    inputControl = dtp;
                    frameHeight = 42;
                }
                else if (spec.IsAddress || IsAddressKey(spec.Key))
                {
                    var addr = new AddressInputControl();
                    addr.SetAddress(spec.InitialValue);
                    inputControl = addr;
                    frameHeight = 128;
                }
                else
                {
                    bool multiline = spec.IsMultiline || IsLongTextKey(spec.Key);
                    var txt = new TextBox
                    {
                        Text = spec.InitialValue ?? string.Empty,
                        Multiline = multiline,
                        AcceptsReturn = multiline,
                        WordWrap = multiline,
                        ReadOnly = spec.IsReadOnly,
                        ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                        UseSystemPasswordChar = !multiline && spec.IsPassword
                    };
                    txt.TextChanged += (s, e) => MarkDirty();
                    inputControl = txt;
                    frameHeight = multiline ? 92 : 40;
                }

                var field = new FormField(spec.Label, inputControl, required: spec.Required, inputHeight: frameHeight);
                _validator.Register(field, () => ValidateSpec(specCap, inputControl));

                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                table.Controls.Add(field, 0, row++);
                _inputs[spec.Key] = inputControl;
                _fields[spec.Key] = field;
                if (_firstInput == null && !spec.IsReadOnly) _firstInput = inputControl;
            }

            BodyPanel.Controls.Add(table);
        }

        private static string ValidateSpec(ModalFieldSpec spec, Control ctrl)
        {
            if (ctrl is SearchableDropdown dd)
            {
                if (spec.Required && string.IsNullOrWhiteSpace(dd.SelectedValue))
                    return "Select a valid " + spec.Label.ToLowerInvariant() + ".";
                return null;
            }
            if (ctrl is PhoneInputControl phone)
            {
                string err;
                if ((spec.Required || phone.HasValue) && !phone.IsValid(out err))
                    return err;
                return null;
            }
            if (ctrl is AddressInputControl addr)
            {
                string err;
                if (!addr.IsValid(spec.Required, out err))
                    return err;
                return null;
            }
            if (ctrl is DateTimePicker dtp)
            {
                if (spec.Required && dtp.ShowCheckBox && !dtp.Checked)
                    return spec.Label + " is required.";
                return null;
            }
            if (ctrl is ComboBox cbo)
            {
                if (spec.Required && cbo.SelectedItem == null)
                    return "Select a " + spec.Label.ToLowerInvariant() + ".";
                return null;
            }
            if (spec.Required && string.IsNullOrWhiteSpace((ctrl.Text ?? string.Empty).Trim()))
                return spec.Label + " is required.";
            return null;
        }

        protected override async Task<bool> OnSubmitAsync()
        {
            if (!_validator.ValidateAll())
            {
                return false;
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ModalFieldSpec spec in _specs)
            {
                Control ctrl = _inputs[spec.Key];
                string val;
                if (ctrl is CheckBox chk) val = chk.Checked ? "true" : "false";
                else if (ctrl is SearchableDropdown dd) val = dd.SelectedValue;
                else if (ctrl is PhoneInputControl phone) val = phone.PhoneNumberE164;
                else if (ctrl is AddressInputControl addr) val = addr.ComposedAddress;
                else if (ctrl is DateTimePicker dtp) val = (!dtp.ShowCheckBox || dtp.Checked) ? dtp.Value.Date.ToString("yyyy-MM-dd") : string.Empty;
                else if (ctrl is ComboBox cbo) val = cbo.SelectedItem != null ? cbo.SelectedItem.ToString() : string.Empty;
                else val = (ctrl.Text ?? string.Empty).Trim();

                values[spec.Key] = val;
            }

            try
            {
                await _onSubmit(values);
                return true;
            }
            catch (ApiException apiEx) when (apiEx.FieldErrors != null && apiEx.FieldErrors.Count > 0)
            {
                FormField firstBad = null;
                foreach (KeyValuePair<string, string[]> pair in apiEx.FieldErrors)
                {
                    if (pair.Value != null && pair.Value.Length > 0 && _fields.TryGetValue(pair.Key, out FormField fld))
                    {
                        fld.SetError(pair.Value[0]);
                        if (firstBad == null) firstBad = fld;
                    }
                }
                if (firstBad != null) firstBad.FocusInput();
                throw;
            }
        }

        private static bool IsPhoneKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            string k = key.ToLowerInvariant();
            return k == "contactnumber" || k == "phone" || k == "mobilenumber";
        }

        private static bool IsAddressKey(string key)
        {
            return !string.IsNullOrWhiteSpace(key) && key.Equals("address", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLongTextKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            switch (key.ToLowerInvariant())
            {
                case "description":
                case "notes":
                case "remarks":
                case "comments":
                case "content":
                case "reportedissue":
                case "inspectionnotes":
                case "resolutionnotes":
                case "reason":
                case "bireason":
                case "bifinding":
                case "expectedoutcome":
                case "purpose":
                    return true;
                default:
                    return false;
            }
        }
    }
}
