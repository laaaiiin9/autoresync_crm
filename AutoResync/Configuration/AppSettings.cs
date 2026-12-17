using System;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace AutoResync.Configuration
{
    /// <summary>
    /// Reads desktop client settings from appsettings.json.
    /// </summary>
    public static class AppSettings
    {
        private static readonly Lazy<IConfigurationRoot> Config = new Lazy<IConfigurationRoot>(() =>
            new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build());

        public static string ApiBaseUrl
        {
            get
            {
                string value = Config.Value["ApiSettings:BaseUrl"];
                return string.IsNullOrWhiteSpace(value) ? "https://localhost:7062" : value.TrimEnd('/');
            }
        }

        public static int ApiTimeoutSeconds
        {
            get
            {
                string raw = Config.Value["ApiSettings:TimeoutSeconds"];
                return int.TryParse(raw, out int seconds) && seconds > 0 ? seconds : 30;
            }
        }
    }
}
