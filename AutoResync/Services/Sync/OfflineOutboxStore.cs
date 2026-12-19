using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AutoResync.Services.Sync
{
    public sealed class PendingSyncMutation
    {
        public Guid EventId { get; set; } = Guid.NewGuid();
        public Guid EntitySyncId { get; set; } = Guid.NewGuid();
        public string EntityName { get; set; } = string.Empty;
        public string Operation { get; set; } = "Create";
        public string HttpMethod { get; set; } = "POST";
        public string RelativeUrl { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = "{}";
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
        public int RetryCount { get; set; }
        public string LastError { get; set; }
    }

    /// <summary>
    /// Local persistent outbox queue and GET response cache stored under %LocalAppData%\AutoResync\sync\.
    /// Survives app restarts and works identically on .NET Framework 4.8 and .NET 10 with zero external dependencies.
    /// </summary>
    public static class OfflineOutboxStore
    {
        private static readonly object SyncLock = new object();
        private static readonly string SyncRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoResync",
            "sync");

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static string GetOutboxPath(int? tenantId)
        {
            Directory.CreateDirectory(SyncRoot);
            string key = tenantId.HasValue ? ("tenant_" + tenantId.Value) : "platform";
            return Path.Combine(SyncRoot, "outbox_" + key + ".json");
        }

        private static string GetCachePath(int? tenantId, string relativeUrl)
        {
            string cacheDir = Path.Combine(SyncRoot, "cache");
            Directory.CreateDirectory(cacheDir);
            string raw = (tenantId.HasValue ? tenantId.Value.ToString() : "platform") + "|" + (relativeUrl ?? string.Empty).ToLowerInvariant();
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                string hex = BitConverter.ToString(hash).Replace("-", string.Empty).Substring(0, 20);
                return Path.Combine(cacheDir, hex + ".json");
            }
        }

        public static List<PendingSyncMutation> LoadPending(int? tenantId)
        {
            lock (SyncLock)
            {
                List<PendingSyncMutation> sqlItems = LocalSqlOfflineStore.LoadPendingOutbox(tenantId);
                if (sqlItems != null) return sqlItems;

                try
                {
                    string path = GetOutboxPath(tenantId);
                    if (!File.Exists(path)) return new List<PendingSyncMutation>();
                    string json = File.ReadAllText(path);
                    return JsonSerializer.Deserialize<List<PendingSyncMutation>>(json, JsonOpts) ?? new List<PendingSyncMutation>();
                }
                catch
                {
                    return new List<PendingSyncMutation>();
                }
            }
        }

        public static void SavePending(int? tenantId, List<PendingSyncMutation> items)
        {
            lock (SyncLock)
            {
                if (LocalSqlOfflineStore.SavePendingOutbox(tenantId, items)) return;

                try
                {
                    string path = GetOutboxPath(tenantId);
                    File.WriteAllText(path, JsonSerializer.Serialize(items ?? new List<PendingSyncMutation>(), JsonOpts));
                }
                catch { }
            }
        }

        public static PendingSyncMutation Enqueue(int? tenantId, string httpMethod, string relativeUrl, string payloadJson)
        {
            var item = new PendingSyncMutation
            {
                EventId = Guid.NewGuid(),
                EntitySyncId = Guid.NewGuid(),
                EntityName = InferEntityName(relativeUrl),
                Operation = InferOperation(httpMethod, relativeUrl),
                HttpMethod = (httpMethod ?? "POST").ToUpperInvariant(),
                RelativeUrl = (relativeUrl ?? string.Empty).TrimStart('/'),
                PayloadJson = string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson,
                OccurredAtUtc = DateTime.UtcNow
            };

            lock (SyncLock)
            {
                List<PendingSyncMutation> list = LoadPending(tenantId);
                list.Add(item);
                SavePending(tenantId, list);
            }
            return item;
        }

        public static void SaveCachedResponse(int? tenantId, string relativeUrl, string jsonBody)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl) || string.IsNullOrWhiteSpace(jsonBody)) return;
            lock (SyncLock)
            {
                if (LocalSqlOfflineStore.SaveCachedResponse(tenantId, relativeUrl, jsonBody)) return;

                try
                {
                    File.WriteAllText(GetCachePath(tenantId, relativeUrl), jsonBody);
                }
                catch { }
            }
        }

        public static string TryLoadCachedResponse(int? tenantId, string relativeUrl)
        {
            lock (SyncLock)
            {
                string sqlCached = LocalSqlOfflineStore.TryLoadCachedResponse(tenantId, relativeUrl);
                if (!string.IsNullOrWhiteSpace(sqlCached)) return sqlCached;

                try
                {
                    string path = GetCachePath(tenantId, relativeUrl);
                    return File.Exists(path) ? File.ReadAllText(path) : null;
                }
                catch
                {
                    return null;
                }
            }
        }

        private static string InferEntityName(string relativeUrl)
        {
            string clean = (relativeUrl ?? string.Empty).Trim('/').ToLowerInvariant();
            string[] parts = clean.Split('/');
            if (parts.Length >= 2 && parts[0] == "api")
            {
                return parts[1];
            }
            return parts.FirstOrDefault() ?? "record";
        }

        private static string InferOperation(string method, string relativeUrl)
        {
            string m = (method ?? "POST").ToUpperInvariant();
            string url = (relativeUrl ?? string.Empty).ToLowerInvariant();
            if (m == "DELETE") return "Archive";
            if (url.EndsWith("/restore")) return "Restore";
            if (m == "PUT") return "Update";
            return "Create";
        }
    }
}
