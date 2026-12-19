using System;
using System.ComponentModel;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Views.Platform.Tenants
{
    public partial class RecoverOwnerForm : BaseForm
    {
        private readonly TenantsApiClient _tenantsClient;
        private readonly OwnerAccountInfoDto _info;

        public RecoverOwnerForm()
        {
            InitializeComponent();
            txtNewEmail.AccessibleName = "New Login Email";
            txtNewPassword.AccessibleName = "New Password";
            txtNewEmail.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtNewEmail, null); };
            txtNewPassword.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtNewPassword, null); };
            txtNewEmail.Validating += (s, e) => ValidateFields();
            txtNewPassword.Validating += (s, e) => ValidateFields();
            Load += (s, e) => ThemeManager.ApplyModernInputFrames(this);
        }

        public RecoverOwnerForm(TenantsApiClient tenantsClient, OwnerAccountInfoDto info) : this()
        {
            _tenantsClient = tenantsClient;
            _info = info;

            if (_info != null)
            {
                Text = "Recover Owner Account - " + _info.CompanyName;
                lblOwnerName.Text = "Owner: " + (_info.OwnerFullName ?? "Company Owner");
                lblCurrentEmail.Text = "Current Login Email: " + (_info.CurrentEmail ?? " - ");
                lblLockStatus.Text = _info.IsLockedOut
                    ? "\u26A0 Lockout Status: Currently Locked Out (saving clears lockout)"
                    : "\u2713 Lockout Status: Active (not locked out)";
                lblLockStatus.ForeColor = _info.IsLockedOut ? Theme.Danger : Theme.Success;
            }
            ClearDirty();
        }

        private bool ValidateFields()
        {
            string newEmail = (txtNewEmail.Text ?? string.Empty).Trim();
            string newPassword = txtNewPassword.Text ?? string.Empty;
            bool ok = true;

            if (!string.IsNullOrWhiteSpace(newEmail) && (!newEmail.Contains("@") || !newEmail.Contains(".")))
            {
                SetFieldError(txtNewEmail, "Enter a valid email address.");
                ok = false;
            }
            else
            {
                SetFieldError(txtNewEmail, null);
            }

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < 8)
            {
                SetFieldError(txtNewPassword, "New password must be at least 8 characters.");
                ok = false;
            }
            else
            {
                SetFieldError(txtNewPassword, null);
            }

            return ok;
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _tenantsClient == null || _info == null)
            {
                return;
            }

            lblError.Text = string.Empty;
            ClearAllFieldErrors();

            string newEmail = (txtNewEmail.Text ?? string.Empty).Trim();
            string newPassword = txtNewPassword.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(newEmail) && string.IsNullOrWhiteSpace(newPassword))
            {
                const string msg = "Provide a new login email, a new password, or both.";
                lblError.Text = msg;
                SetFieldError(txtNewEmail, msg);
                FocusFirstInvalidControl();
                return;
            }

            if (!ValidateFields())
            {
                lblError.Text = "Please review the highlighted fields and try again.";
                FocusFirstInvalidControl();
                return;
            }

            btnSave.Enabled = false;
            btnSave.Text = "Saving...";
            try
            {
                await _tenantsClient.RecoverOwnerAccountAsync(_info.TenantId, new RecoverOwnerAccountRequestDto
                {
                    NewEmail = string.IsNullOrWhiteSpace(newEmail) ? null : newEmail,
                    NewPassword = string.IsNullOrWhiteSpace(newPassword) ? null : newPassword
                });
                ClearDirty();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblError.Text = UserMessageService.FormatUserMessage(ex);
                btnSave.Enabled = true;
                btnSave.Text = "Save Recovery";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
