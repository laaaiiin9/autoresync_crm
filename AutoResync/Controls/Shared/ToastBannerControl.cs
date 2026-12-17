using System;
using System.Drawing;
using System.Windows.Forms;
using AutoResync.Helpers.Dialogs;
using AutoResync.Themes;

namespace AutoResync.Controls.Shared
{
    public partial class ToastBannerControl : UserControl
    {
        public ToastBannerControl()
        {
            InitializeComponent();
        }

        public void ShowToast(string message, ToastLevel level = ToastLevel.Info)
        {
            tmrAutoHide.Stop();

            string prefix;
            switch (level)
            {
                case ToastLevel.Success:
                    BackColor = Theme.Success;
                    prefix = "\u2713 ";
                    break;
                case ToastLevel.Warning:
                    BackColor = Theme.Warning;
                    prefix = "\u26A0 ";
                    break;
                case ToastLevel.Error:
                    BackColor = Theme.Danger;
                    prefix = "\u2715 ";
                    break;
                default:
                    BackColor = Theme.TealDeep;
                    prefix = "\u2139 ";
                    break;
            }

            lblMessage.ForeColor = Color.White;
            lblMessage.Text = prefix + (message ?? string.Empty);
            btnClose.ForeColor = Color.White;
            btnClose.BackColor = BackColor;

            Visible = true;
            BringToFront();
            tmrAutoHide.Start();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            tmrAutoHide.Stop();
            Visible = false;
        }

        private void tmrAutoHide_Tick(object sender, EventArgs e)
        {
            tmrAutoHide.Stop();
            Visible = false;
        }
    }
}
