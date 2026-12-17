using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.DTOs.Auth;
using AutoResync.Services.Errors;
using AutoResync.Themes;

namespace AutoResync.Views.Auth
{
    public partial class TermsAcceptanceForm : BaseForm
    {
        private readonly AuthApiClient _authApiClient;
        private readonly PendingTermsDto _terms;

        public TermsAcceptanceForm()
        {
            InitializeComponent();
        }

        public TermsAcceptanceForm(AuthApiClient authApiClient, PendingTermsDto terms) : this()
        {
            _authApiClient = authApiClient;
            _terms = terms;

            if (_terms != null)
            {
                Text = "Terms & Conditions  -  " + (_terms.VersionNumber ?? "Latest");
                lblVersion.Text = string.Format("TERMS & CONDITIONS  \u2022  {0}", _terms.VersionNumber ?? "v1.0");
                lblTitle.Text = string.IsNullOrWhiteSpace(_terms.Title) ? "Platform Terms & Conditions" : _terms.Title;
                txtContent.Text = (_terms.Content ?? string.Empty).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                chkAgree.Text = "I have read and agree to the Terms & Conditions (" + (_terms.VersionNumber ?? "current version") + ")";
            }
        }

        private void chkAgree_CheckedChanged(object sender, EventArgs e)
        {
            btnAccept.Enabled = chkAgree.Checked;
        }

        private async void btnAccept_Click(object sender, EventArgs e)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _authApiClient == null || _terms == null)
            {
                return;
            }

            if (!chkAgree.Checked)
            {
                return;
            }

            lblError.Text = string.Empty;
            btnAccept.Enabled = false;
            btnDecline.Enabled = false;
            btnAccept.Text = "Saving...";

            try
            {
                await _authApiClient.AcceptTermsAsync(_terms.TermsVersionId);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblError.Text = UserMessageService.FormatUserMessage(ex);
                btnAccept.Text = "Accept & Continue";
                btnAccept.Enabled = chkAgree.Checked;
                btnDecline.Enabled = true;
            }
        }

        private void btnDecline_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void pnlFooter_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(AppTheme.Border))
            {
                e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            }
        }
    }
}
