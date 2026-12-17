using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.Resources;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Views.Auth
{
    public partial class LoginForm : BaseForm
    {
        private readonly AuthApiClient _authApiClient;
        private bool _isSubmitting;
        private bool _passwordVisible;

        public LoginForm()
        {
            InitializeComponent();
        }

        public LoginForm(AuthApiClient authApiClient) : this()
        {
            _authApiClient = authApiClient;
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            BackColor = Theme.Navy;
            pnlCard.BackColor = Theme.Surface;
            lblBrand.ForeColor = Theme.Navy;
            lblSubtitle.ForeColor = Theme.TextSecondary;
            lblEmailError.BackColor = Color.Transparent;
            lblEmailError.ForeColor = Theme.Danger;
            lblPasswordError.BackColor = Color.Transparent;
            lblPasswordError.ForeColor = Theme.Danger;
            lblCapsLock.BackColor = Color.Transparent;
            lblCapsLock.ForeColor = Theme.Warning;
            lnkForgotPassword.LinkColor = Theme.TealDeep;
            lnkForgotPassword.ActiveLinkColor = Theme.SlateBlue;
            ThemeManager.ApplyRoundedCorners(pnlCard, Theme.RadiusLarge);
            ThemeManager.ApplyRoundedCorners(btnSignIn, Theme.RadiusMedium);
            ThemeManager.ApplyRoundedCorners(btnTogglePassword, Theme.RadiusSM);

            if (_authApiClient != null)
            {
                string remembered = _authApiClient.GetRememberedEmail();
                if (!string.IsNullOrWhiteSpace(remembered))
                {
                    txtEmail.Text = remembered;
                    chkRememberMe.Checked = true;
                }
            }

            UpdateCapsLockIndicator();
            CenterCard();
        }

        private async void LoginForm_Shown(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _authApiClient == null)
            {
                return;
            }

            // Attempt silent DPAPI session restore if the user previously enabled Remember Me
            if (chkRememberMe.Checked)
            {
                SetLoading(true, "Restoring session...");
                try
                {
                    bool restored = await _authApiClient.TryRestoreSessionAsync();
                    if (restored)
                    {
                        AllowCloseWithoutPrompt();
                        DialogResult = DialogResult.OK;
                        Close();
                        return;
                    }
                }
                finally
                {
                    SetLoading(false);
                }
            }

            if (string.IsNullOrWhiteSpace(txtEmail.Text))
                txtEmail.Focus();
            else
                txtPassword.Focus();
        }

        private void LoginForm_Activated(object sender, EventArgs e)
        {
            UpdateCapsLockIndicator();
        }

        private void LoginForm_Resize(object sender, EventArgs e)
        {
            CenterCard();
        }

        private void CenterCard()
        {
            if (pnlCard == null) return;
            pnlCard.Left = Math.Max(16, (ClientSize.Width - pnlCard.Width) / 2);
            pnlCard.Top = Math.Max(16, (ClientSize.Height - pnlCard.Height) / 2);
        }

        private void pnlCard_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var accentBrush = new SolidBrush(Theme.PrimaryButtonBg))
            {
                e.Graphics.FillRectangle(accentBrush, 0, 0, pnlCard.Width, 4);
            }
            using (var pen = new Pen(Theme.BorderSubtle))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, pnlCard.Width - 1, pnlCard.Height - 1);
            }
        }

        private void btnTogglePassword_Click(object sender, EventArgs e)
        {
            _passwordVisible = !_passwordVisible;
            txtPassword.UseSystemPasswordChar = !_passwordVisible;
            btnTogglePassword.Text = _passwordVisible ? "Hide" : "Show";
            txtPassword.Focus();
        }

        private void txtPassword_CapsCheck(object sender, EventArgs e)
        {
            UpdateCapsLockIndicator();
        }

        private void txtPassword_KeyEvent(object sender, KeyEventArgs e)
        {
            UpdateCapsLockIndicator();
        }

        private void UpdateCapsLockIndicator()
        {
            bool capsOn = Control.IsKeyLocked(Keys.CapsLock);
            lblCapsLock.Text = capsOn ? ("\u26A0 " + Messages.Login_CapsLockWarning) : string.Empty;
            lblCapsLock.Visible = capsOn;
        }

        private void lnkForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            UserMessageService.ShowActionDialog(
                this,
                Messages.Login_ForgotPasswordTitle,
                Messages.Login_ForgotPasswordBody,
                Messages.Button_Understood,
                isError: false);
        }

        private void txtEmail_TextChanged(object sender, EventArgs e)
        {
            SetFieldError(txtEmail, null);
            lblEmailError.Visible = false;
            lblError.Visible = false;
        }

        private void txtPassword_TextChanged(object sender, EventArgs e)
        {
            SetFieldError(txtPassword, null);
            lblPasswordError.Visible = false;
            lblError.Visible = false;
        }

        private void txtEmail_Validating(object sender, CancelEventArgs e)
        {
            ValidateEmailField();
        }

        private void txtPassword_Validating(object sender, CancelEventArgs e)
        {
            ValidatePasswordField();
        }

        private bool ValidateEmailField()
        {
            string email = (txtEmail.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                const string msg = "Please enter your email address.";
                lblEmailError.Text = msg;
                lblEmailError.Visible = true;
                SetFieldError(txtEmail, msg);
                return false;
            }
            if (!email.Contains("@") || !email.Contains("."))
            {
                const string msg = "Enter a valid email address (for example, name@company.com).";
                lblEmailError.Text = msg;
                lblEmailError.Visible = true;
                SetFieldError(txtEmail, msg);
                return false;
            }
            lblEmailError.Visible = false;
            SetFieldError(txtEmail, null);
            return true;
        }

        private bool ValidatePasswordField()
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                const string msg = "Please enter your password.";
                lblPasswordError.Text = msg;
                lblPasswordError.Visible = true;
                SetFieldError(txtPassword, msg);
                return false;
            }
            lblPasswordError.Visible = false;
            SetFieldError(txtPassword, null);
            return true;
        }

        private async void btnSignIn_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _authApiClient == null || _isSubmitting)
            {
                return;
            }

            lblError.Visible = false;
            ClearAllFieldErrors();

            bool emailValid = ValidateEmailField();
            bool passwordValid = ValidatePasswordField();
            if (!emailValid || !passwordValid)
            {
                FocusFirstInvalidControl();
                return;
            }

            _isSubmitting = true;
            SetLoading(true, "Signing in...");
            try
            {
                AuthLoginResult result = await _authApiClient.LoginAsync(txtEmail.Text.Trim(), txtPassword.Text, chkRememberMe.Checked);
                if (!result.Succeeded)
                {
                    ShowError(result.ErrorMessage);
                    txtPassword.Focus();
                    txtPassword.SelectAll();
                    return;
                }

                AllowCloseWithoutPrompt();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                ShowError(UserMessageService.FormatUserMessage(ex, isLoginContext: true));
            }
            finally
            {
                _isSubmitting = false;
                SetLoading(false);
            }
        }

        private void SetLoading(bool isLoading, string statusText = "Signing in...")
        {
            btnSignIn.Enabled = !isLoading;
            btnSignIn.Text = isLoading ? statusText : "Sign In";
            txtEmail.Enabled = !isLoading;
            txtPassword.Enabled = !isLoading;
            btnTogglePassword.Enabled = !isLoading;
            chkRememberMe.Enabled = !isLoading;
            Cursor = isLoading ? Cursors.WaitCursor : Cursors.Default;
        }

        private void ShowError(string message)
        {
            lblError.Text = "\u2715 " + (message ?? string.Empty);
            lblError.Visible = !string.IsNullOrWhiteSpace(message);
        }
    }
}
