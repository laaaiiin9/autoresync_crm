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
            BackColor = Theme.CanvasBackground;
            pnlCard.BackColor = Color.White;
            pnlCard.Padding = new Padding(28, 88, 28, 28);
            pnlCard.Size = new Size(440, 404);

            lblBrand.Visible = false;
            lblSubtitle.Visible = false;

            ThemeManager.ApplyTheme(this);
            ThemeManager.ApplyModernInputFrames(pnlCard);

            BackColor = Theme.CanvasBackground;
            pnlCard.BackColor = Color.White;
            lblEmail.ForeColor = Theme.DialogTextPrimary;
            lblEmail.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
            lblPassword.ForeColor = Theme.DialogTextPrimary;
            lblPassword.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
            lblEmailError.BackColor = Color.Transparent;
            lblEmailError.ForeColor = Theme.DialogError;
            lblPasswordError.BackColor = Color.Transparent;
            lblPasswordError.ForeColor = Theme.DialogError;
            lblCapsLock.BackColor = Color.Transparent;
            lblCapsLock.ForeColor = Theme.Warning;
            chkRememberMe.ForeColor = Theme.DialogTextSecondary;
            lnkForgotPassword.LinkColor = Theme.DialogPrimary;
            lnkForgotPassword.ActiveLinkColor = Theme.DialogPrimaryHover;

            // Align Show button to exact same 36px height as the rounded password input frame
            btnTogglePassword.Size = new Size(68, 34);
            btnTogglePassword.Margin = new Padding(8, 0, 0, 0);
            btnTogglePassword.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            // Style Sign In button full-width to align with inputs and options row
            btnSignIn.Tag = "NoTheme";
            btnSignIn.FlatStyle = FlatStyle.Flat;
            btnSignIn.FlatAppearance.BorderSize = 0;
            btnSignIn.BackColor = Color.White;
            btnSignIn.Dock = DockStyle.Fill;
            btnSignIn.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnSignIn.Height = 44;
            btnSignIn.MinimumSize = new Size(0, 44);
            btnSignIn.Margin = new Padding(0, 14, 0, 2);
            bool signInHovered = false;
            btnSignIn.MouseEnter += (s, ev) => { signInHovered = true; btnSignIn.Invalidate(); };
            btnSignIn.MouseLeave += (s, ev) => { signInHovered = false; btnSignIn.Invalidate(); };
            btnSignIn.Paint += (s, ev) =>
            {
                ev.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var clear = new SolidBrush(Color.White))
                    ev.Graphics.FillRectangle(clear, btnSignIn.ClientRectangle);
                Rectangle r = new Rectangle(0, 0, Math.Max(1, btnSignIn.Width - 1), Math.Max(1, btnSignIn.Height - 1));
                Color fill = !btnSignIn.Enabled
                    ? Color.FromArgb(148, 163, 184)
                    : (signInHovered ? Theme.DialogPrimaryHover : Theme.DialogPrimary);
                using (GraphicsPath p = Theme.CreateRoundedRectPath(r, 6))
                using (var b = new SolidBrush(fill))
                    ev.Graphics.FillPath(b, p);
                TextRenderer.DrawText(
                    ev.Graphics,
                    btnSignIn.Text,
                    new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                    r,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };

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
            // Consistent #15192B dark header banner matching BaseDialog / Create Loyalty Program
            Rectangle headerRect = new Rectangle(0, 0, pnlCard.Width, 74);
            using (var headerBrush = new SolidBrush(ColorTranslator.FromHtml("#15192B")))
            {
                e.Graphics.FillRectangle(headerBrush, headerRect);
            }

            TextRenderer.DrawText(
                e.Graphics,
                "AutoResync",
                new Font("Segoe UI Semibold", 14.5f, FontStyle.Bold),
                new Rectangle(26, 10, pnlCard.Width - 52, 34),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(
                e.Graphics,
                "Sign in to your AutoResync workspace",
                new Font("Segoe UI", 9.25f, FontStyle.Regular),
                new Rectangle(26, 44, pnlCard.Width - 52, 22),
                Color.FromArgb(186, 204, 220),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            using (var pen = new Pen(Color.FromArgb(203, 213, 225), 1f))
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
                lblEmailError.Text = "\u26A0 Please enter your email address.";
                lblEmailError.Visible = true;
                return false;
            }
            if (!email.Contains("@") || !email.Contains("."))
            {
                lblEmailError.Text = "\u26A0 Enter a valid email address (for example, name@company.com).";
                lblEmailError.Visible = true;
                return false;
            }
            lblEmailError.Visible = false;
            return true;
        }

        private bool ValidatePasswordField()
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblPasswordError.Text = "\u26A0 Please enter your password.";
                lblPasswordError.Visible = true;
                return false;
            }
            lblPasswordError.Visible = false;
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
                if (!emailValid) txtEmail.Focus();
                else txtPassword.Focus();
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
