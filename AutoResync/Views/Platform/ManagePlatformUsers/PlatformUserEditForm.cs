using System;
using System.ComponentModel;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Errors;

namespace AutoResync.Views.Platform.PlatformUsers
{
    public partial class PlatformUserEditForm : BaseForm
    {
        private readonly PlatformUsersApiClient _usersClient;
        private readonly PlatformUserDto _existing;

        public PlatformUserEditForm()
        {
            InitializeComponent();
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
            WireValidationAndAccessibility();
            Load += (s, e) => AutoResync.Themes.ThemeManager.ApplyModernInputFrames(this);
        }

        public PlatformUserEditForm(PlatformUsersApiClient usersClient, PlatformUserDto existing) : this()
        {
            _usersClient = usersClient;
            _existing = existing;

            bool isEdit = _existing != null;
            Text = isEdit ? "Edit Platform User" : "Add Platform User";
            btnSave.Text = isEdit ? "Save Changes" : "Create Admin";

            lblEmail.Visible = !isEdit;
            txtEmail.Visible = !isEdit;
            lblPassword.Visible = !isEdit;
            txtPassword.Visible = !isEdit;

            lblStatus.Visible = isEdit;
            cboStatus.Visible = isEdit;

            if (isEdit)
            {
                txtFirstName.Text = _existing.FirstName ?? string.Empty;
                txtLastName.Text = _existing.LastName ?? string.Empty;
                SelectStatus(_existing.Status);
            }
            ClearDirty();
        }

        private void WireValidationAndAccessibility()
        {
            txtFirstName.AccessibleName = "First Name";
            txtLastName.AccessibleName = "Last Name";
            txtEmail.AccessibleName = "Email Address";
            txtPassword.AccessibleName = "Password";
            cboStatus.AccessibleName = "Account Status";

            txtFirstName.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtFirstName, null); };
            txtLastName.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtLastName, null); };
            txtEmail.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtEmail, null); };
            txtPassword.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtPassword, null); };
            cboStatus.SelectedIndexChanged += (s, e) => MarkDirty();

            txtFirstName.Validating += (s, e) => ValidateRequired(txtFirstName, "First Name is required.");
            txtLastName.Validating += (s, e) => ValidateRequired(txtLastName, "Last Name is required.");
            txtEmail.Validating += (s, e) => { if (txtEmail.Visible) ValidateEmail(); };
            txtPassword.Validating += (s, e) => { if (txtPassword.Visible) ValidatePassword(); };
        }

        private bool ValidateRequired(TextBox tb, string message)
        {
            if (string.IsNullOrWhiteSpace(tb.Text)) { SetFieldError(tb, message); return false; }
            SetFieldError(tb, null);
            return true;
        }

        private bool ValidateEmail()
        {
            string val = (txtEmail.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(val) || !val.Contains("@") || !val.Contains("."))
            {
                SetFieldError(txtEmail, "Enter a valid Email Address.");
                return false;
            }
            SetFieldError(txtEmail, null);
            return true;
        }

        private bool ValidatePassword()
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text) || txtPassword.Text.Length < 8)
            {
                SetFieldError(txtPassword, "Password must be at least 8 characters.");
                return false;
            }
            SetFieldError(txtPassword, null);
            return true;
        }

        private void SelectStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return;
            for (int i = 0; i < cboStatus.Items.Count; i++)
            {
                string opt = cboStatus.Items[i].ToString();
                if (opt.EndsWith("- " + status.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    cboStatus.SelectedIndex = i;
                    return;
                }
            }
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _usersClient == null)
            {
                return;
            }

            lblError.Text = string.Empty;
            ClearAllFieldErrors();

            bool ok = true;
            ok &= ValidateRequired(txtFirstName, "First Name is required.");
            ok &= ValidateRequired(txtLastName, "Last Name is required.");
            if (_existing == null)
            {
                ok &= ValidateEmail();
                ok &= ValidatePassword();
            }

            if (!ok)
            {
                lblError.Text = "Please review the highlighted fields and try again.";
                FocusFirstInvalidControl();
                return;
            }

            string first = txtFirstName.Text.Trim();
            string last = txtLastName.Text.Trim();

            btnSave.Enabled = false;
            try
            {
                if (_existing == null)
                {
                    await _usersClient.CreateAsync(new CreatePlatformUserRequestDto
                    {
                        FirstName = first,
                        LastName = last,
                        Email = txtEmail.Text.Trim(),
                        Password = txtPassword.Text,
                        RoleName = "SuperAdmin"
                    });
                }
                else
                {
                    int status = int.Parse(cboStatus.SelectedItem.ToString().Split('-')[0].Trim());
                    await _usersClient.UpdateAsync(_existing.Id, new UpdatePlatformUserRequestDto
                    {
                        FirstName = first,
                        LastName = last,
                        Status = status
                    });
                }

                ClearDirty();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblError.Text = UserMessageService.FormatUserMessage(ex);
                btnSave.Enabled = true;
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
