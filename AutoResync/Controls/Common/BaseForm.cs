using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Concrete, Visual Studio Designer-safe base Form that applies the central Dark Navy/Blue theme,
    /// provides ErrorProvider helpers, keyboard shortcuts (Ctrl+S, Esc), and an unsaved-changes guard.
    /// </summary>
    public class BaseForm : Form
    {
        private readonly ErrorProvider _errorProvider;
        private readonly List<Control> _invalidControls = new List<Control>();
        private bool _isDirty;
        private bool _allowCloseWithoutPrompt;

        public BaseForm()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = Theme.CanvasBackground;
            ForeColor = Theme.TextPrimary;
            Font = Theme.BodyFont;

            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                try
                {
                    var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (exeIcon != null) Icon = exeIcon;
                }
                catch
                {
                    // Ignore in design-time or restricted environments
                }
            }

            _errorProvider = new ErrorProvider
            {
                BlinkStyle = ErrorBlinkStyle.NeverBlink
            };
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        protected bool IsDirty
        {
            get { return _isDirty; }
            set { _isDirty = value; }
        }

        protected ErrorProvider FormErrorProvider
        {
            get { return _errorProvider; }
        }

        protected void MarkDirty()
        {
            _isDirty = true;
        }

        protected void ClearDirty()
        {
            _isDirty = false;
        }

        protected void AllowCloseWithoutPrompt()
        {
            _allowCloseWithoutPrompt = true;
        }

        protected void SetFieldError(Control control, string message)
        {
            if (control == null) return;
            _errorProvider.SetError(control, message ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(message))
            {
                if (!_invalidControls.Contains(control))
                {
                    _invalidControls.Add(control);
                }
            }
            else
            {
                _invalidControls.Remove(control);
            }
        }

        protected void ClearAllFieldErrors()
        {
            _errorProvider.Clear();
            _invalidControls.Clear();
        }

        protected bool FocusFirstInvalidControl()
        {
            if (_invalidControls.Count == 0) return false;
            Control first = _invalidControls[0];
            if (first != null && !first.IsDisposed && first.CanFocus)
            {
                first.Focus();
            }
            return true;
        }

        protected virtual bool AutoApplyTheme => true;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode)
            {
                return;
            }
            if (AutoApplyTheme)
            {
                ThemeManager.ApplyTheme(this);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.S && AcceptButton is Button saveBtn && saveBtn.Enabled)
            {
                e.SuppressKeyPress = true;
                saveBtn.PerformClick();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode)
            {
                return;
            }

            if (_isDirty && !_allowCloseWithoutPrompt && DialogResult != DialogResult.OK && e.CloseReason == CloseReason.UserClosing)
            {
                if (!ConfirmDiscardChanges())
                {
                    e.Cancel = true;
                }
            }
        }

        private bool ConfirmDiscardChanges()
        {
            using (var dlg = new Form
            {
                Text = "Unsaved Changes",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                Size = new Size(420, 185),
                BackColor = Theme.Surface,
                ForeColor = Theme.TextPrimary,
                Font = Theme.BodyFont
            })
            {
                ThemeManager.ApplyTitleBarTheme(dlg);

                var lbl = new Label
                {
                    Text = "You have unsaved changes. If you leave now, your edits will be lost.",
                    Location = new Point(20, 22),
                    Size = new Size(364, 54),
                    ForeColor = Theme.TextPrimary
                };

                var btnKeep = new Button
                {
                    Name = "btnKeepEditing",
                    Text = "Keep editing",
                    Location = new Point(144, 96),
                    Size = new Size(112, 34),
                    DialogResult = DialogResult.Cancel
                };
                var btnDiscard = new Button
                {
                    Name = "btnDiscardDelete",
                    Text = "Discard changes",
                    Location = new Point(264, 96),
                    Size = new Size(124, 34),
                    DialogResult = DialogResult.OK
                };

                ThemeManager.StyleButton(btnKeep);
                ThemeManager.StyleButton(btnDiscard);

                dlg.Controls.Add(lbl);
                dlg.Controls.Add(btnKeep);
                dlg.Controls.Add(btnDiscard);
                dlg.AcceptButton = btnKeep;
                dlg.CancelButton = btnKeep;

                return dlg.ShowDialog(this) == DialogResult.OK;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _errorProvider.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
