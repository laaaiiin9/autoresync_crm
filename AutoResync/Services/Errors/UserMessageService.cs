using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Resources;
using AutoResync.Services.Api;
using AutoResync.Themes;

namespace AutoResync.Services.Errors
{
    /// <summary>
    /// Centralized client message & exception mapping service.
    /// Translates HTTP status codes and network failures into plain-language messages from Messages.resx,
    /// logs full technical diagnostics locally with a trace ID, and never shows stack traces or SQL to users.
    /// </summary>
    public static class UserMessageService
    {
        private static readonly string LogDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoResync",
            "logs");

        public static string FormatUserMessage(Exception ex, bool isLoginContext = false)
        {
            if (ex == null) return Messages.Error_Unexpected;

            if (ex is ApiException apiEx)
            {
                string friendly = MapApiException(apiEx, isLoginContext);
                if (!string.IsNullOrWhiteSpace(apiEx.TraceId) && (int)apiEx.StatusCode >= 500)
                {
                    return string.Format(Messages.Error_ReferenceFormat, friendly, apiEx.TraceId);
                }
                return friendly;
            }

            if (ex is HttpRequestException)
            {
                LogException(ex, "NetworkFailure", null);
                return Messages.Error_ServerUnreachable;
            }

            if (ex is TaskCanceledException || ex is TimeoutException)
            {
                LogException(ex, "RequestTimeout", null);
                return Messages.Error_RequestTimeout;
            }

            string traceId = NewClientTraceId();
            LogException(ex, "UnexpectedClientError", traceId);
            return string.Format(Messages.Error_ReferenceFormat, Messages.Error_Unexpected, traceId);
        }

        private static string MapApiException(ApiException ex, bool isLoginContext)
        {
            int code = (int)ex.StatusCode;
            bool hasSafeDetail = !string.IsNullOrWhiteSpace(ex.Message) && !LooksTechnical(ex.Message);

            if (code == (int)HttpStatusCode.Unauthorized)
            {
                if (isLoginContext)
                {
                    // Preserve account lockout / suspended / expired messages when safe, otherwise generic credentials message
                    if (hasSafeDetail &&
                        (ex.Message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         ex.Message.IndexOf("suspended", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         ex.Message.IndexOf("expired", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         ex.Message.IndexOf("subscription", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        return ex.Message;
                    }
                    return Messages.Error_InvalidCredentials;
                }
                return Messages.Error_SessionExpired;
            }

            if (code == (int)HttpStatusCode.Forbidden)
                return hasSafeDetail ? ex.Message : Messages.Error_AccessDenied;

            if (code == (int)HttpStatusCode.NotFound)
                return hasSafeDetail ? ex.Message : Messages.Error_NotFound;

            if (code == (int)HttpStatusCode.Conflict)
                return hasSafeDetail ? ex.Message : Messages.Error_Conflict;

            if (code == 422 || code == (int)HttpStatusCode.BadRequest)
                return hasSafeDetail ? ex.Message : Messages.Error_Validation;

            if (code >= 500)
            {
                LogException(ex, "ServerError_" + code, ex.TraceId);
                return Messages.Error_ServerError;
            }

            return hasSafeDetail ? ex.Message : Messages.Error_Unexpected;
        }

        private static bool LooksTechnical(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            return text.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("SqlException", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("SELECT ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("INSERT ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("UPDATE ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("StackTrace", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("   at ", StringComparison.Ordinal) >= 0;
        }

        public static string NewClientTraceId()
        {
            return "CL-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant();
        }

        public static void LogException(Exception ex, string context, string traceId)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
                string logPath = Path.Combine(LogDirectory, "client.log");
                string entry = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss} UTC] [{1}] TraceId={2}{3}{4}{3}---{3}",
                    DateTime.UtcNow,
                    context ?? "Error",
                    string.IsNullOrWhiteSpace(traceId) ? "N/A" : traceId,
                    Environment.NewLine,
                    ex != null ? ex.ToString() : "(no exception)");
                File.AppendAllText(logPath, entry);
            }
            catch
            {
                // Never crash while writing logs
            }
        }

        public static void ShowActionDialog(
            IWin32Window owner,
            string title,
            string message,
            string primaryActionText = null,
            bool isError = false)
        {
            string btnLabel = string.IsNullOrWhiteSpace(primaryActionText) ? Messages.Button_Understood : primaryActionText;
            using (var dlg = new Form
            {
                Text = title ?? "AutoResync",
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = owner == null,
                Size = new Size(460, 210),
                BackColor = Theme.Surface,
                ForeColor = Theme.TextPrimary,
                Font = Theme.BodyFont
            })
            {
                ThemeManager.ApplyTitleBarTheme(dlg);

                var lblIcon = new Label
                {
                    Text = isError ? "\u2715" : "\u2139",
                    Font = new Font(Theme.FontFamilyName, 16f, FontStyle.Bold),
                    ForeColor = isError ? Theme.Danger : Theme.Info,
                    Location = new Point(20, 22),
                    Size = new Size(34, 34),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                var lblBody = new Label
                {
                    Text = message ?? string.Empty,
                    Location = new Point(62, 22),
                    Size = new Size(368, 86),
                    ForeColor = Theme.TextPrimary
                };

                var btnAction = new Button
                {
                    Name = isError ? "btnErrorPrimary" : "btnInfoSave",
                    Text = btnLabel,
                    Location = new Point(310, 120),
                    Size = new Size(120, 34),
                    DialogResult = DialogResult.OK
                };
                ThemeManager.StyleButton(btnAction);

                dlg.Controls.Add(lblIcon);
                dlg.Controls.Add(lblBody);
                dlg.Controls.Add(btnAction);
                dlg.AcceptButton = btnAction;
                dlg.CancelButton = btnAction;
                dlg.ShowDialog(owner);
            }
        }

        public static bool ConfirmDestructiveAction(
            IWin32Window owner,
            string title,
            string message,
            string destructiveActionText,
            string cancelActionText = "Cancel")
        {
            using (var dlg = new Form
            {
                Text = title ?? "Confirm Action",
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                Size = new Size(460, 210),
                BackColor = Theme.Surface,
                ForeColor = Theme.TextPrimary,
                Font = Theme.BodyFont
            })
            {
                ThemeManager.ApplyTitleBarTheme(dlg);

                var lblIcon = new Label
                {
                    Text = "\u26A0",
                    Font = new Font(Theme.FontFamilyName, 16f, FontStyle.Bold),
                    ForeColor = Theme.Warning,
                    Location = new Point(20, 22),
                    Size = new Size(34, 34),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                var lblBody = new Label
                {
                    Text = message ?? string.Empty,
                    Location = new Point(62, 22),
                    Size = new Size(368, 86),
                    ForeColor = Theme.TextPrimary
                };

                var btnCancel = new Button
                {
                    Name = "btnCancelConfirm",
                    Text = cancelActionText,
                    Location = new Point(176, 120),
                    Size = new Size(110, 34),
                    DialogResult = DialogResult.Cancel
                };

                var btnConfirm = new Button
                {
                    Name = "btnDeleteConfirm",
                    Text = destructiveActionText,
                    Location = new Point(294, 120),
                    Size = new Size(136, 34),
                    DialogResult = DialogResult.OK
                };

                ThemeManager.StyleButton(btnCancel);
                ThemeManager.StyleButton(btnConfirm);

                dlg.Controls.Add(lblIcon);
                dlg.Controls.Add(lblBody);
                dlg.Controls.Add(btnCancel);
                dlg.Controls.Add(btnConfirm);
                dlg.AcceptButton = btnCancel;
                dlg.CancelButton = btnCancel;

                return dlg.ShowDialog(owner) == DialogResult.OK;
            }
        }
    }
}
