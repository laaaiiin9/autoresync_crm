using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Themes;

namespace AutoResync.Controls.Modals
{
    /// <summary>
    /// Standard archive / soft-delete confirmation dialog built on BaseDialog
    /// with a destructive red action button and plain-language preservation note.
    /// </summary>
    public sealed class SoftDeleteConfirmDialog : BaseDialog
    {
        public SoftDeleteConfirmDialog(
            string entityLabel,
            string recordDisplayName,
            string preservationNote,
            string actionVerb = "Archive")
            : base(actionVerb + " " + entityLabel + "?", actionVerb, null, 480, 275)
        {
            // Style primary button as destructive red (#B91C1C)
            PrimaryButton.BackColor = Theme.DialogError;
            PrimaryButton.ForeColor = Color.White;
            PrimaryButton.FlatAppearance.MouseOverBackColor = Theme.DangerHover;
            PrimaryButton.FlatAppearance.MouseDownBackColor = Theme.DangerHover;

            // Default AcceptButton to Cancel so accidental Enter does not archive
            AcceptButton = CancelDialogButton;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            var lblIcon = new Label
            {
                Text = "\u26A0",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Theme.DialogError,
                AutoSize = true,
                Margin = new Padding(0, 0, 8, 0)
            };

            var lblBody = new Label
            {
                Text = string.Format(
                    "\"{0}\" will be moved to archived records.\r\n\r\n{1}\r\n\r\nAre you sure you want to continue?",
                    recordDisplayName,
                    preservationNote),
                Font = Theme.DialogInputFont,
                ForeColor = Theme.DialogTextPrimary,
                AutoSize = true,
                MaximumSize = new Size(375, 0)
            };

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(lblIcon, 0, 0);
            layout.Controls.Add(lblBody, 1, 0);

            BodyPanel.AutoScroll = false;
            BodyPanel.Controls.Add(layout);
        }

        protected override Task<bool> OnSubmitAsync()
        {
            return Task.FromResult(true);
        }
    }
}
