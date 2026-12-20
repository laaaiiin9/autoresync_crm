using System;
using System.IO;
using AutoResync.Services.Session;
using Microsoft.Extensions.Configuration;
#if NET
using Microsoft.Data.SqlClient;
#else
using System.Data.SqlClient;
#endif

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

        public static string TenantId =>
            Config.Value["TenantInstallation:TenantId"];

        public static string InstallationId
        {
            get
            {
                string value = Config.Value["TenantInstallation:InstallationId"];
                return string.IsNullOrWhiteSpace(value)
                    ? Environment.MachineName
                    : value.Trim();
            }
        }

        /// <summary>
        /// Base local SQL Server connection string used to derive per-tenant
        /// local CRM databases (AutoResync_Tenant_001, AutoResync_Tenant_002, ...).
        /// </summary>
        public static string LocalOfflineStoreConnection =>
            FirstNonEmpty(
                Config.Value["ConnectionStrings:LocalOfflineDb"],
                "Data Source=.\\SQLLocal;Initial Catalog=AutoResync_LocalDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;");

        /// <summary>
        /// Resolves the tenant-specific local CRM database. An explicit
        /// installation connection wins; otherwise the database name is derived
        /// from the authenticated tenant so each tenant has its own local copy
        /// (AutoResync_Tenant_001, AutoResync_Tenant_002, ...).
        /// </summary>
        public static string LocalDatabaseConnection
        {
            get
            {
                string configured = Config.Value["TenantInstallation:LocalDatabaseConnection"];
                if (!string.IsNullOrWhiteSpace(configured))
                    return configured.Trim();

                string shared = LocalOfflineStoreConnection;
                int? tenantId = UserSession.TenantId;
                if (!tenantId.HasValue || string.IsNullOrWhiteSpace(shared))
                    return shared;

                return BuildTenantLocalConnection(shared, tenantId.Value);
            }
        }

        private static string BuildTenantLocalConnection(string sharedConnection, int tenantId)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(sharedConnection)
                {
                    InitialCatalog = "AutoResync_Tenant_" + tenantId.ToString("000")
                };
                return builder.ConnectionString;
            }
            catch
            {
                return sharedConnection;
            }
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }
    }
}
