using System.Drawing;
using System.Windows.Forms;
using AutoResync.Services.Session;
using AutoResync.Themes;

namespace AutoResync.Controls.Common
{
    /// <summary>
    /// Clean module landing card used while individual Phase 7-9 modules are being rolled out.
    /// </summary>
    public sealed class PlaceholderModulePage : BaseModulePage
    {
        public PlaceholderModulePage(string title, string subtitle, string phaseHint)
            : base(title, subtitle)
        {
            var card = new Panel
            {
                Dock = DockStyle.Top,
                Height = 170,
                BackColor = AppTheme.Surface,
                Padding = new Padding(24)
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            string scopeText = UserSession.IsPlatformUser
                ? "Platform Environment (Super Admin)"
                : string.Format("Tenant Environment - {0}", UserSession.CompanyName ?? "Tenant Workspace");

            var lblHeading = new Label
            {
                Text = title + " Module Ready",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = AppTheme.MainText,
                AutoSize = true,
                Location = new Point(24, 24)
            };

            var lblScope = new Label
            {
                Text = scopeText + "  |  Roles: " + string.Join(", ", UserSession.Roles),
                ForeColor = AppTheme.Primary,
                AutoSize = true,
                Location = new Point(24, 56)
            };

            var lblHint = new Label
            {
                Text = phaseHint,
                ForeColor = AppTheme.SecondaryText,
                AutoSize = false,
                Size = new Size(680, 48),
                Location = new Point(24, 90)
            };

            card.Controls.Add(lblHeading);
            card.Controls.Add(lblScope);
            card.Controls.Add(lblHint);

            BodyPanel.Controls.Add(card);
        }
    }
}
