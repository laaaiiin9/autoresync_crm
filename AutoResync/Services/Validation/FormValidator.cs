using System;
using System.Collections.Generic;
using AutoResync.Controls.Common;

namespace AutoResync.Services.Validation
{
    /// <summary>
    /// Shared validation coordinator for FormField instances:
    /// runs all field validators on submit and focuses the first invalid field.
    /// </summary>
    public sealed class FormValidator
    {
        private readonly List<FormField> _fields = new List<FormField>();

        public FormField Register(FormField field, Func<string> validator)
        {
            if (field == null) return null;
            field.SetValidator(validator);
            if (!_fields.Contains(field))
            {
                _fields.Add(field);
            }
            return field;
        }

        public bool ValidateAll()
        {
            FormField firstInvalid = null;
            foreach (FormField field in _fields)
            {
                if (!field.ValidateField() && firstInvalid == null)
                {
                    firstInvalid = field;
                }
            }

            if (firstInvalid != null)
            {
                firstInvalid.FocusInput();
                return false;
            }
            return true;
        }

        public void ClearAll()
        {
            foreach (FormField field in _fields)
            {
                field.ClearError();
            }
        }
    }
}
