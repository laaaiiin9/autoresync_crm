using System.Globalization;
using System.Resources;

namespace AutoResync.Resources
{
    /// <summary>
    /// Strongly-typed accessor for AutoResync/Resources/Messages.resx,
    /// compatible with both .NET Framework 4.8 and .NET 10.
    /// </summary>
    internal static class Messages
    {
        private static readonly ResourceManager ResourceMan =
            new ResourceManager("AutoResync.Resources.Messages", typeof(Messages).Assembly);

        private static string Get(string key, string fallback)
        {
            try
            {
                string val = ResourceMan.GetString(key, CultureInfo.CurrentUICulture);
                return string.IsNullOrWhiteSpace(val) ? fallback : val;
            }
            catch
            {
                return fallback;
            }
        }

        public static string Error_ServerUnreachable => Get("Error_ServerUnreachable",
            "We couldn't reach the AutoResync server. Check your connection and try again.");
        public static string Error_RequestTimeout => Get("Error_RequestTimeout",
            "The request took too long to complete. Check your connection and try again.");
        public static string Error_SessionExpired => Get("Error_SessionExpired",
            "Your session has expired. Sign in again to continue.");
        public static string Error_InvalidCredentials => Get("Error_InvalidCredentials",
            "We couldn't sign you in with those credentials. Check your email and password and try again.");
        public static string Error_AccessDenied => Get("Error_AccessDenied",
            "You don't have permission to perform this action.");
        public static string Error_NotFound => Get("Error_NotFound",
            "The requested record could not be found.");
        public static string Error_Conflict => Get("Error_Conflict",
            "This change conflicts with an existing record. Refresh and try again.");
        public static string Error_Validation => Get("Error_Validation",
            "Please review the highlighted fields and try again.");
        public static string Error_ServerError => Get("Error_ServerError",
            "We couldn't complete your request right now. Please try again.");
        public static string Error_Unexpected => Get("Error_Unexpected",
            "Something unexpected happened. Please try again.");
        public static string Error_ReferenceFormat => Get("Error_ReferenceFormat",
            "{0}\r\nReference: {1}");
        public static string Login_ForgotPasswordTitle => Get("Login_ForgotPasswordTitle", "Password Recovery");
        public static string Login_ForgotPasswordBody => Get("Login_ForgotPasswordBody",
            "Ask your Company Owner or Platform Administrator to reset your password.");
        public static string Login_CapsLockWarning => Get("Login_CapsLockWarning",
            "Caps Lock is on. Passwords are case-sensitive.");
        public static string Button_Understood => Get("Button_Understood", "Got it");
        public static string Button_CloseApp => Get("Button_CloseApp", "Close app");
        public static string Button_Continue => Get("Button_Continue", "Continue");
    }
}
