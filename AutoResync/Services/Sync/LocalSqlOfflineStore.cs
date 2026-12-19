using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AutoResync.DTOs.Auth;
#if NET
using Microsoft.Data.SqlClient;
#else
using System.Data.SqlClient;
#endif

namespace AutoResync.Services.Sync
{
    /// <summary>
    /// Stores offline login sessions, cached GET responses, and pending sync mutations
    /// directly inside the local SQL Server database (.\SQLLocal -> AutoResync_LocalDB).
    /// Automatically creates AutoResync_LocalDB and its 3 offline tables on first use.
    /// </summary>
    public static class LocalSqlOfflineStore
    {
        private const string DefaultConnectionString =
            "Data Source=.\\SQLLocal;Initial Catalog=AutoResync_LocalDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;";

        private static readonly object InitLock = new object();
        private static bool _schemaReady;
        private static string _cachedConnStr;

        private static string GetConnectionString()
        {
            if (!string.IsNullOrWhiteSpace(_cachedConnStr)) return _cachedConnStr;

            try
            {
                string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
                if (File.Exists(settingsPath))
                {
                    using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(settingsPath)))
                    {
                        if (doc.RootElement.TryGetProperty("ConnectionStrings", out JsonElement cs) &&
                            cs.TryGetProperty("LocalOfflineDb", out JsonElement val))
                        {
                            string s = val.GetString();
                            if (!string.IsNullOrWhiteSpace(s))
                            {
                                _cachedConnStr = s;
                                return _cachedConnStr;
                            }
                        }
                    }
                }
            }
            catch { }

            _cachedConnStr = DefaultConnectionString;
            return _cachedConnStr;
        }

        public static bool EnsureDatabaseAndTables()
        {
            if (_schemaReady) return true;
            lock (InitLock)
            {
                if (_schemaReady) return true;
                try
                {
                    var csb = new SqlConnectionStringBuilder(GetConnectionString());
                    string dbName = string.IsNullOrWhiteSpace(csb.InitialCatalog) ? "AutoResync_LocalDB" : csb.InitialCatalog;

                    var masterBuilder = new SqlConnectionStringBuilder(csb.ConnectionString)
                    {
                        InitialCatalog = "master",
                        ConnectTimeout = 4
                    };

                    using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
                    {
                        masterConn.Open();
                        using (var cmd = masterConn.CreateCommand())
                        {
                            cmd.CommandText =
                                "IF DB_ID(@db) IS NULL BEGIN DECLARE @sql NVARCHAR(300) = N'CREATE DATABASE ' + QUOTENAME(@db); EXEC(@sql); END";
                            cmd.Parameters.AddWithValue("@db", dbName);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    using (var conn = new SqlConnection(csb.ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = @"
IF OBJECT_ID('dbo.OfflineSessionCache', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OfflineSessionCache (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Email NVARCHAR(256) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        TenantId INT NULL,
        CompanyName NVARCHAR(200) NULL,
        SessionJson NVARCHAR(MAX) NOT NULL,
        CachedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END

IF OBJECT_ID('dbo.OfflineResponseCache', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OfflineResponseCache (
        CacheKey NVARCHAR(64) PRIMARY KEY,
        TenantId INT NULL,
        RelativeUrl NVARCHAR(1000) NOT NULL,
        ResponseJson NVARCHAR(MAX) NOT NULL,
        UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END

IF OBJECT_ID('dbo.SyncOutbox', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SyncOutbox (
        EventId UNIQUEIDENTIFIER PRIMARY KEY,
        EntitySyncId UNIQUEIDENTIFIER NOT NULL,
        TenantId INT NULL,
        EntityName NVARCHAR(120) NOT NULL,
        Operation NVARCHAR(50) NOT NULL,
        HttpMethod NVARCHAR(16) NOT NULL,
        RelativeUrl NVARCHAR(1000) NOT NULL,
        PayloadJson NVARCHAR(MAX) NOT NULL,
        OccurredAtUtc DATETIME2 NOT NULL,
        RetryCount INT NOT NULL DEFAULT 0,
        LastError NVARCHAR(1000) NULL,
        IsSynced BIT NOT NULL DEFAULT 0,
        SyncedAtUtc DATETIME2 NULL
    );
END";
                            cmd.ExecuteNonQuery();
                        }
                    }

                    _schemaReady = true;
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static string ComputeSha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }

        private static string BuildCacheKey(int? tenantId, string relativeUrl)
        {
            string raw = (tenantId.HasValue ? tenantId.Value.ToString() : "platform") + "|" + (relativeUrl ?? string.Empty).Trim().ToLowerInvariant();
            return ComputeSha256(raw);
        }

        public static bool SaveOfflineSession(AuthResponseDto session, string passwordHash)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.Email) || !EnsureDatabaseAndTables()) return false;
            try
            {
                string json = JsonSerializer.Serialize(session);
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.OfflineSessionCache WHERE LOWER(Email) = LOWER(@Email))
    UPDATE dbo.OfflineSessionCache
    SET PasswordHash = @PasswordHash, TenantId = @TenantId, CompanyName = @CompanyName, SessionJson = @SessionJson, CachedAtUtc = SYSUTCDATETIME()
    WHERE LOWER(Email) = LOWER(@Email);
ELSE
    INSERT INTO dbo.OfflineSessionCache (Email, PasswordHash, TenantId, CompanyName, SessionJson, CachedAtUtc)
    VALUES (@Email, @PasswordHash, @TenantId, @CompanyName, @SessionJson, SYSUTCDATETIME());";
                        cmd.Parameters.AddWithValue("@Email", session.Email.Trim());
                        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash ?? string.Empty);
                        cmd.Parameters.AddWithValue("@TenantId", session.TenantId.HasValue ? (object)session.TenantId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@CompanyName", (object)(session.CompanyName ?? string.Empty));
                        cmd.Parameters.AddWithValue("@SessionJson", json);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AuthResponseDto TryOfflineLogin(string email, string passwordHash)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(passwordHash) || !EnsureDatabaseAndTables()) return null;
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
SELECT TOP 1 SessionJson
FROM dbo.OfflineSessionCache
WHERE LOWER(Email) = LOWER(@Email) AND PasswordHash = @PasswordHash;";
                        cmd.Parameters.AddWithValue("@Email", email.Trim());
                        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        object raw = cmd.ExecuteScalar();
                        if (raw == null || raw == DBNull.Value) return null;
                        return JsonSerializer.Deserialize<AuthResponseDto>(raw.ToString());
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static bool SaveCachedResponse(int? tenantId, string relativeUrl, string jsonBody)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl) || string.IsNullOrWhiteSpace(jsonBody) || !EnsureDatabaseAndTables()) return false;
            try
            {
                string key = BuildCacheKey(tenantId, relativeUrl);
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.OfflineResponseCache WHERE CacheKey = @CacheKey)
    UPDATE dbo.OfflineResponseCache
    SET ResponseJson = @ResponseJson, UpdatedAtUtc = SYSUTCDATETIME()
    WHERE CacheKey = @CacheKey;
ELSE
    INSERT INTO dbo.OfflineResponseCache (CacheKey, TenantId, RelativeUrl, ResponseJson, UpdatedAtUtc)
    VALUES (@CacheKey, @TenantId, @RelativeUrl, @ResponseJson, SYSUTCDATETIME());";
                        cmd.Parameters.AddWithValue("@CacheKey", key);
                        cmd.Parameters.AddWithValue("@TenantId", tenantId.HasValue ? (object)tenantId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@RelativeUrl", relativeUrl.Trim());
                        cmd.Parameters.AddWithValue("@ResponseJson", jsonBody);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string TryLoadCachedResponse(int? tenantId, string relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl) || !EnsureDatabaseAndTables()) return null;
            try
            {
                string key = BuildCacheKey(tenantId, relativeUrl);
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT ResponseJson FROM dbo.OfflineResponseCache WHERE CacheKey = @CacheKey;";
                        cmd.Parameters.AddWithValue("@CacheKey", key);
                        object raw = cmd.ExecuteScalar();
                        return raw == null || raw == DBNull.Value ? null : raw.ToString();
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static List<PendingSyncMutation> LoadPendingOutbox(int? tenantId)
        {
            if (!EnsureDatabaseAndTables()) return null;
            try
            {
                var list = new List<PendingSyncMutation>();
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = tenantId.HasValue
                            ? "SELECT EventId, EntitySyncId, EntityName, Operation, HttpMethod, RelativeUrl, PayloadJson, OccurredAtUtc, RetryCount, LastError FROM dbo.SyncOutbox WHERE IsSynced = 0 AND TenantId = @TenantId ORDER BY OccurredAtUtc ASC;"
                            : "SELECT EventId, EntitySyncId, EntityName, Operation, HttpMethod, RelativeUrl, PayloadJson, OccurredAtUtc, RetryCount, LastError FROM dbo.SyncOutbox WHERE IsSynced = 0 AND TenantId IS NULL ORDER BY OccurredAtUtc ASC;";
                        if (tenantId.HasValue) cmd.Parameters.AddWithValue("@TenantId", tenantId.Value);

                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                list.Add(new PendingSyncMutation
                                {
                                    EventId = r.GetGuid(0),
                                    EntitySyncId = r.GetGuid(1),
                                    EntityName = r.GetString(2),
                                    Operation = r.GetString(3),
                                    HttpMethod = r.GetString(4),
                                    RelativeUrl = r.GetString(5),
                                    PayloadJson = r.GetString(6),
                                    OccurredAtUtc = r.GetDateTime(7),
                                    RetryCount = r.GetInt32(8),
                                    LastError = r.IsDBNull(9) ? null : r.GetString(9)
                                });
                            }
                        }
                    }
                }
                return list;
            }
            catch
            {
                return null;
            }
        }

        public static bool SavePendingOutbox(int? tenantId, List<PendingSyncMutation> remaining)
        {
            if (!EnsureDatabaseAndTables()) return false;
            try
            {
                var remainingIds = new HashSet<Guid>();
                if (remaining != null)
                {
                    foreach (var m in remaining) remainingIds.Add(m.EventId);
                }

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    // Mark any previously pending rows that are no longer in 'remaining' as synced
                    var existingPending = LoadPendingOutbox(tenantId) ?? new List<PendingSyncMutation>();
                    foreach (var old in existingPending)
                    {
                        if (!remainingIds.Contains(old.EventId))
                        {
                            using (var markCmd = conn.CreateCommand())
                            {
                                markCmd.CommandText = "UPDATE dbo.SyncOutbox SET IsSynced = 1, SyncedAtUtc = SYSUTCDATETIME() WHERE EventId = @EventId;";
                                markCmd.Parameters.AddWithValue("@EventId", old.EventId);
                                markCmd.ExecuteNonQuery();
                            }
                        }
                    }

                    // Upsert remaining pending mutations
                    if (remaining != null)
                    {
                        foreach (var item in remaining)
                        {
                            using (var upCmd = conn.CreateCommand())
                            {
                                upCmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.SyncOutbox WHERE EventId = @EventId)
    UPDATE dbo.SyncOutbox
    SET RetryCount = @RetryCount, LastError = @LastError, IsSynced = 0
    WHERE EventId = @EventId;
ELSE
    INSERT INTO dbo.SyncOutbox (EventId, EntitySyncId, TenantId, EntityName, Operation, HttpMethod, RelativeUrl, PayloadJson, OccurredAtUtc, RetryCount, LastError, IsSynced)
    VALUES (@EventId, @EntitySyncId, @TenantId, @EntityName, @Operation, @HttpMethod, @RelativeUrl, @PayloadJson, @OccurredAtUtc, @RetryCount, @LastError, 0);";
                                upCmd.Parameters.AddWithValue("@EventId", item.EventId);
                                upCmd.Parameters.AddWithValue("@EntitySyncId", item.EntitySyncId);
                                upCmd.Parameters.AddWithValue("@TenantId", tenantId.HasValue ? (object)tenantId.Value : DBNull.Value);
                                upCmd.Parameters.AddWithValue("@EntityName", item.EntityName ?? "record");
                                upCmd.Parameters.AddWithValue("@Operation", item.Operation ?? "Create");
                                upCmd.Parameters.AddWithValue("@HttpMethod", item.HttpMethod ?? "POST");
                                upCmd.Parameters.AddWithValue("@RelativeUrl", item.RelativeUrl ?? string.Empty);
                                upCmd.Parameters.AddWithValue("@PayloadJson", item.PayloadJson ?? "{}");
                                upCmd.Parameters.AddWithValue("@OccurredAtUtc", item.OccurredAtUtc);
                                upCmd.Parameters.AddWithValue("@RetryCount", item.RetryCount);
                                upCmd.Parameters.AddWithValue("@LastError", (object)item.LastError ?? DBNull.Value);
                                upCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
