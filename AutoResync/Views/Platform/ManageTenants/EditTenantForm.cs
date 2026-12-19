using System;
using System.ComponentModel;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Errors;

namespace AutoResync.Views.Platform.Tenants
{
    public partial class EditTenantForm : BaseForm
    {
        private readonly TenantsApiClient _tenantsClient;
        private readonly int _tenantId;

        public EditTenantForm()
        {
            InitializeComponent();
            WireValidationAndAccessibility();
            Load += (s, e) => AutoResync.Themes.ThemeManager.ApplyModernInputFrames(this);
        }

        public EditTenantForm(TenantsApiClient tenantsClient, TenantDetailDto existing) : this()
        {
            _tenantsClient = tenantsClient;
            if (existing != null)
            {
                _tenantId = existing.Id;
                Text = "Edit Company - " + existing.CompanyName;
                txtCompanyName.Text = existing.CompanyName ?? string.Empty;
                txtBusinessEmail.Text = existing.BusinessEmail ?? string.Empty;
                phoneContact.SetPhoneNumber(existing.ContactNumber);
                addressInput.SetAddress(existing.Address);
            }
            ClearDirty();
        }

        private void WireValidationAndAccessibility()
        {
            txtCompanyName.AccessibleName = "Company Name";
            txtBusinessEmail.AccessibleName = "Business Email";
            phoneContact.AccessibleName = "Contact Number";
            addressInput.AccessibleName = "Company Address";

            txtCompanyName.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtCompanyName, null); };
            txtBusinessEmail.TextChanged += (s, e) => { MarkDirty(); SetFieldError(txtBusinessEmail, null); };

            txtCompanyName.Validating += (s, e) => ValidateCompanyName();
            txtBusinessEmail.Validating += (s, e) => ValidateBusinessEmail();
        }

        private bool ValidateCompanyName()
        {
            if (string.IsNullOrWhiteSpace(txtCompanyName.Text))
            {
                SetFieldError(txtCompanyName, "Company Name is required.");
                return false;
            }
            SetFieldError(txtCompanyName, null);
            return true;
        }

        private bool ValidateBusinessEmail()
        {
            string val = (txtBusinessEmail.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(val) || !val.Contains("@") || !val.Contains("."))
            {
                SetFieldError(txtBusinessEmail, "Enter a valid Business Email.");
                return false;
            }
            SetFieldError(txtBusinessEmail, null);
            return true;
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _tenantsClient == null)
            {
                return;
            }

            lblError.Text = string.Empty;
            ClearAllFieldErrors();

            bool ok = true;
            ok &= ValidateCompanyName();
            ok &= ValidateBusinessEmail();

            string phoneErr;
            if (!phoneContact.IsValid(out phoneErr)) { SetFieldError(phoneContact, phoneErr); ok = false; }
            else SetFieldError(phoneContact, null);

            string addrErr;
            if (!addressInput.IsValid(true, out addrErr)) { SetFieldError(addressInput, addrErr); ok = false; }
            else SetFieldError(addressInput, null);

            if (!ok)
            {
                lblError.Text = "Please review the highlighted fields and try again.";
                FocusFirstInvalidControl();
                return;
            }

            btnSave.Enabled = false;
            btnSave.Text = "Saving...";
            try
            {
                await _tenantsClient.UpdateAsync(_tenantId, new UpdateTenantRequestDto
                {
                    CompanyName = txtCompanyName.Text.Trim(),
                    BusinessEmail = txtBusinessEmail.Text.Trim(),
                    ContactNumber = phoneContact.PhoneNumberE164,
                    Address = addressInput.ComposedAddress
                });

                ClearDirty();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblError.Text = UserMessageService.FormatUserMessage(ex);
                btnSave.Enabled = true;
                btnSave.Text = "Save Changes";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
