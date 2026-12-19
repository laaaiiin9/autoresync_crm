using System;
using System.ComponentModel;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Errors;

namespace AutoResync.Views.Platform.Tenants
{
    public partial class RegisterTenantForm : BaseForm
    {
        private readonly TenantsApiClient _tenantsClient;

        public RegisterTenantForm()
        {
            InitializeComponent();
            if (cboPlan.Items.Count > 1) cboPlan.SelectedIndex = 1;
            if (cboBilling.Items.Count > 0) cboBilling.SelectedIndex = 0;
            WireValidationAndAccessibility();
            Load += (s, e) => AutoResync.Themes.ThemeManager.ApplyModernInputFrames(this);
        }

        public RegisterTenantForm(TenantsApiClient tenantsClient) : this()
        {
            _tenantsClient = tenantsClient;
        }

        private void WireValidationAndAccessibility()
        {
            txtCompanyName.AccessibleName = "Company Name";
            txtBusinessEmail.AccessibleName = "Business Email";
            phoneContact.AccessibleName = "Contact Number";
            addressInput.AccessibleName = "Company Address";
            cboPlan.AccessibleName = "Subscription Plan";
            cboBilling.AccessibleName = "Billing Period";
            txtOwnerFirst.AccessibleName = "Owner First Name";
            txtOwnerLast.AccessibleName = "Owner Last Name";
            txtOwnerEmail.AccessibleName = "Owner Login Email";
            txtOwnerPassword.AccessibleName = "Owner Password";

            txtCompanyName.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtCompanyName, null); };
            txtBusinessEmail.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtBusinessEmail, null); };
            txtOwnerFirst.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtOwnerFirst, null); };
            txtOwnerLast.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtOwnerLast, null); };
            txtOwnerEmail.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtOwnerEmail, null); };
            txtOwnerPassword.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtOwnerPassword, null); };

            txtCompanyName.Validating += (s, e) => ValidateRequired(txtCompanyName, "Company Name is required.");
            txtBusinessEmail.Validating += (s, e) => ValidateEmail(txtBusinessEmail, "Enter a valid Business Email.");
            txtOwnerFirst.Validating += (s, e) => ValidateRequired(txtOwnerFirst, "Owner First Name is required.");
            txtOwnerLast.Validating += (s, e) => ValidateRequired(txtOwnerLast, "Owner Last Name is required.");
            txtOwnerEmail.Validating += (s, e) => ValidateEmail(txtOwnerEmail, "Enter a valid Owner Login Email.");
            txtOwnerPassword.Validating += (s, e) => ValidatePassword();
        }

        private bool ValidateRequired(TextBox tb, string message)
        {
            if (string.IsNullOrWhiteSpace(tb.Text)) { SetFieldError(tb, message); return false; }
            SetFieldError(tb, null);
            return true;
        }

        private bool ValidateEmail(TextBox tb, string message)
        {
            string val = (tb.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(val) || !val.Contains("@") || !val.Contains("."))
            {
                SetFieldError(tb, message);
                return false;
            }
            SetFieldError(tb, null);
            return true;
        }

        private bool ValidatePassword()
        {
            if (string.IsNullOrWhiteSpace(txtOwnerPassword.Text) || txtOwnerPassword.Text.Length < 8)
            {
                SetFieldError(txtOwnerPassword, "Owner password must be at least 8 characters.");
                return false;
            }
            SetFieldError(txtOwnerPassword, null);
            return true;
        }

        private async void btnProvision_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _tenantsClient == null)
            {
                return;
            }

            lblError.Text = string.Empty;
            ClearAllFieldErrors();

            bool ok = true;
            ok &= ValidateRequired(txtCompanyName, "Company Name is required.");
            ok &= ValidateEmail(txtBusinessEmail, "Enter a valid Business Email.");

            string phoneErr;
            if (!phoneContact.IsValid(out phoneErr)) { SetFieldError(phoneContact, phoneErr); ok = false; }
            else SetFieldError(phoneContact, null);

            string addrErr;
            if (!addressInput.IsValid(true, out addrErr)) { SetFieldError(addressInput, addrErr); ok = false; }
            else SetFieldError(addressInput, null);

            ok &= ValidateRequired(txtOwnerFirst, "Owner First Name is required.");
            ok &= ValidateRequired(txtOwnerLast, "Owner Last Name is required.");
            ok &= ValidateEmail(txtOwnerEmail, "Enter a valid Owner Login Email.");
            ok &= ValidatePassword();

            if (!ok)
            {
                lblError.Text = "Please review the highlighted fields and try again.";
                FocusFirstInvalidControl();
                return;
            }

            btnProvision.Enabled = false;
            btnProvision.Text = "Provisioning...";
            try
            {
                await _tenantsClient.RegisterAndProvisionAsync(new RegisterTenantRequestDto
                {
                    CompanyName = txtCompanyName.Text.Trim(),
                    CompanyCode = string.Empty,
                    BusinessEmail = txtBusinessEmail.Text.Trim(),
                    ContactNumber = phoneContact.PhoneNumberE164,
                    Address = addressInput.ComposedAddress,
                    SubscriptionPlanId = cboPlan.SelectedIndex + 1,
                    BillingPeriod = cboBilling.SelectedIndex + 1,
                    InitialOwnerFirstName = txtOwnerFirst.Text.Trim(),
                    InitialOwnerLastName = txtOwnerLast.Text.Trim(),
                    InitialOwnerEmail = txtOwnerEmail.Text.Trim(),
                    InitialOwnerPassword = txtOwnerPassword.Text
                });

                ClearDirty();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblError.Text = UserMessageService.FormatUserMessage(ex);
                btnProvision.Enabled = true;
                btnProvision.Text = "Provision";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
