#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.domain.Enums;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public sealed class LocalSyncQueueStats
    {
        public bool IsLocalDbConnected { get; set; }
        public int PendingCount { get; set; }
        public int InProgressCount { get; set; }
        public int SyncedCount { get; set; }
        public int FailedCount { get; set; }
        public int ConflictCount { get; set; }
        public DateTime? LastSyncedAtUtc { get; set; }
        public string LastError { get; set; }
    }

    public sealed class SyncQueueRowDto
    {
        public string Source { get; set; }
        public string EntityName { get; set; }
        public string Operation { get; set; }
        public string Status { get; set; }
        public int RetryCount { get; set; }
        public string OccurredAt { get; set; }
        public string Details { get; set; }
    }

    public static class LocalEfOutboxStore
    {
        private const int MaxBatchSize = 50;

        public static int GetPendingCount()
        {
            if (!LocalUnitOfWork.IsConfigured)
                return 0;

            try
            {
                using var db = LocalUnitOfWork.CreateContext();
                int? tenantId = UserSession.TenantId;
                return db.SyncOutbox.Count(x =>
                    (x.Status == SyncStatus.Pending || x.Status == SyncStatus.Failed || x.Status == SyncStatus.InProgress)
                    && (!tenantId.HasValue || x.TenantId == null || x.TenantId == tenantId.Value));
            }
            catch
            {
                return 0;
            }
        }

        public static async Task<LocalSyncQueueStats> GetStatsAsync(CancellationToken ct = default)
        {
            var stats = new LocalSyncQueueStats();
            if (!LocalUnitOfWork.IsConfigured)
                return stats;

            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct))
                    return stats;

                stats.IsLocalDbConnected = true;
                int? tenantId = UserSession.TenantId;
                var q = db.SyncOutbox.AsNoTracking()
                    .Where(x => !tenantId.HasValue || x.TenantId == null || x.TenantId == tenantId.Value);

                var grouped = await q.GroupBy(x => x.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct);

                foreach (var g in grouped)
                {
                    if (g.Status == SyncStatus.Pending) stats.PendingCount = g.Count;
                    else if (g.Status == SyncStatus.InProgress) stats.InProgressCount = g.Count;
                    else if (g.Status == SyncStatus.Synced) stats.SyncedCount = g.Count;
                    else if (g.Status == SyncStatus.Failed) stats.FailedCount = g.Count;
                    else if (g.Status == SyncStatus.Conflict) stats.ConflictCount = g.Count;
                }

                var openConflicts = await db.SyncConflicts.AsNoTracking().CountAsync(c => !c.IsResolved, ct);
                stats.ConflictCount = Math.Max(stats.ConflictCount, openConflicts);

                var meta = await db.SyncMetadata.AsNoTracking()
                    .FirstOrDefaultAsync(m => m.NodeIdentifier == LocalSyncStateStore.NodeIdentifier, ct);
                if (meta != null)
                {
                    stats.LastSyncedAtUtc = meta.LastPullCheckpointUtc ?? meta.LastPushCheckpointUtc;
                    stats.LastError = meta.LastError;
                }
            }
            catch
            {
                stats.IsLocalDbConnected = false;
            }

            return stats;
        }

        public static async Task<List<SyncQueueRowDto>> GetRecentQueueRowsAsync(CancellationToken ct = default)
        {
            var rows = new List<SyncQueueRowDto>();
            if (!LocalUnitOfWork.IsConfigured) return rows;

            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return rows;

                int? tenantId = UserSession.TenantId;
                var items = await db.SyncOutbox.AsNoTracking()
                    .Where(x => !tenantId.HasValue || x.TenantId == null || x.TenantId == tenantId.Value)
                    .OrderByDescending(x => x.Id)
                    .Take(50)
                    .ToListAsync(ct);

                foreach (var x in items)
                {
                    rows.Add(new SyncQueueRowDto
                    {
                        Source = "Local SQL",
                        EntityName = FormatEntityDisplayName(x.EntityName),
                        Operation = x.Operation,
                        Status = x.Status.ToString(),
                        RetryCount = x.RetryCount,
                        OccurredAt = x.OccurredAt.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt"),
                        Details = BuildHumanReadableSentence(
                            x.EntityName,
                            x.Operation,
                            x.Status.ToString(),
                            x.RetryCount,
                            x.OccurredAt.ToLocalTime(),
                            x.PayloadJson,
                            x.LastError)
                    });
                }

                var conflicts = await db.SyncConflicts.AsNoTracking()
                    .Where(c => !c.IsResolved)
                    .OrderByDescending(c => c.Id)
                    .Take(25)
                    .ToListAsync(ct);

                foreach (var c in conflicts)
                {
                    string entityLabel = FormatEntityDisplayName(c.EntityName);
                    string subject = ExtractRecordSummary(c.EntityName, c.LocalPayloadJson ?? c.CloudPayloadJson);
                    string conflictSentence = string.Format(
                        "A synchronization conflict occurred on {0}{1} on {2:MMMM dd, yyyy} at {2:hh:mm tt}. {3}",
                        entityLabel,
                        string.IsNullOrWhiteSpace(subject) ? string.Empty : " (" + subject + ")",
                        c.CreatedAt.ToLocalTime(),
                        string.IsNullOrWhiteSpace(c.ConflictReason)
                            ? "Both the local database and the cloud database modified this record before it could sync."
                            : c.ConflictReason);

                    rows.Insert(0, new SyncQueueRowDto
                    {
                        Source = "Conflict",
                        EntityName = entityLabel,
                        Operation = "Conflict",
                        Status = "Conflict",
                        RetryCount = 0,
                        OccurredAt = c.CreatedAt.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt"),
                        Details = conflictSentence
                    });
                }
            }
            catch { }

            return rows;
        }

        private static string FormatEntityDisplayName(string entityName)
        {
            switch ((entityName ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "customers": return "Customer";
                case "vehicles": return "Vehicle";
                case "inquiries": return "Customer Inquiry";
                case "inquiry-conversions": return "Inquiry Conversion";
                case "repair-jobs": return "Repair Job";
                case "branches": return "Branch";
                case "equipment": return "Equipment";
                case "payments": return "Payment";
                case "feedback": return "Feedback / Complaint";
                case "loyalty-programs": return "Loyalty Program";
                case "discounts": return "Discount Promotion";
                default: return string.IsNullOrWhiteSpace(entityName) ? "Record" : entityName;
            }
        }

        private static string BuildHumanReadableSentence(
            string entityName,
            string operation,
            string status,
            int retryCount,
            DateTime localTime,
            string payloadJson,
            string lastError)
        {
            string entityLabel = FormatEntityDisplayName(entityName);
            string recordSummary = ExtractRecordSummary(entityName, payloadJson);
            string target = string.IsNullOrWhiteSpace(recordSummary)
                ? "a " + entityLabel + " record"
                : entityLabel + " (" + recordSummary + ")";

            string actionPhrase;
            string opLower = (operation ?? string.Empty).Trim().ToLowerInvariant();
            if (string.Equals(entityName, "inquiry-conversions", StringComparison.OrdinalIgnoreCase))
                actionPhrase = "Converted a customer inquiry into a customer record";
            else if (opLower == "create" || opLower == "insert")
                actionPhrase = "Created " + target;
            else if (opLower == "update")
                actionPhrase = "Updated " + target;
            else if (opLower == "softdelete" || opLower == "delete")
                actionPhrase = "Archived " + target;
            else if (opLower == "restore")
                actionPhrase = "Restored " + target;
            else
                actionPhrase = "Performed '" + operation + "' on " + target;

            string statusPhrase;
            string stLower = (status ?? string.Empty).Trim().ToLowerInvariant();
            if (stLower == "synced")
                statusPhrase = "This change has been successfully synchronized to the cloud database.";
            else if (stLower == "pending")
                statusPhrase = "This change is saved locally and waiting to be pushed to the cloud database.";
            else if (stLower == "inprogress")
                statusPhrase = "This change is currently being synchronized to the cloud database.";
            else if (stLower == "failed")
                statusPhrase = string.Format("Synchronization failed after {0} attempt(s).", Math.Max(1, retryCount));
            else if (stLower == "conflict")
                statusPhrase = "A sync conflict was detected between the local and cloud versions of this record.";
            else
                statusPhrase = "Current status: " + status + ".";

            string errorNote = !string.IsNullOrWhiteSpace(lastError)
                ? Environment.NewLine + Environment.NewLine + "Reason: " + lastError.Trim()
                : string.Empty;

            return string.Format(
                "{0} locally on {1:MMMM dd, yyyy} at {1:hh:mm tt}.{2}{2}{3}{4}",
                actionPhrase,
                localTime,
                Environment.NewLine,
                statusPhrase,
                errorNote);
        }

        private static string ExtractRecordSummary(string entityName, string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson)) return string.Empty;
            try
            {
                using (var doc = System.Text.Json.JsonDocument.Parse(payloadJson))
                {
                    var r = doc.RootElement;
                    string first = ReadJsonString(r, "FirstName");
                    string last = ReadJsonString(r, "LastName");
                    string fullName = (first + " " + last).Trim();
                    string code = ReadJsonString(r, "CustomerCode");
                    if (!string.IsNullOrWhiteSpace(fullName))
                        return !string.IsNullOrWhiteSpace(code) ? fullName + ", Code: " + code : fullName;

                    string refNo = ReadJsonString(r, "ReferenceNumber");
                    string contact = ReadJsonString(r, "ContactName");
                    string subject = ReadJsonString(r, "Subject");
                    if (!string.IsNullOrWhiteSpace(refNo) || !string.IsNullOrWhiteSpace(contact))
                    {
                        var parts = new List<string>();
                        if (!string.IsNullOrWhiteSpace(refNo)) parts.Add(refNo);
                        if (!string.IsNullOrWhiteSpace(contact)) parts.Add(contact);
                        if (!string.IsNullOrWhiteSpace(subject)) parts.Add(subject);
                        return string.Join(" \u2014 ", parts);
                    }

                    string jobNo = ReadJsonString(r, "JobNumber");
                    if (!string.IsNullOrWhiteSpace(jobNo)) return "Job " + jobNo;

                    string plate = ReadJsonString(r, "PlateNumber");
                    string make = ReadJsonString(r, "Make");
                    string model = ReadJsonString(r, "Model");
                    if (!string.IsNullOrWhiteSpace(plate))
                        return (plate + " " + (make + " " + model).Trim()).Trim();

                    string name = ReadJsonString(r, "Name");
                    string promo = ReadJsonString(r, "PromoCode");
                    if (!string.IsNullOrWhiteSpace(name))
                        return !string.IsNullOrWhiteSpace(promo) ? name + " (" + promo + ")" : name;
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        private static string ReadJsonString(System.Text.Json.JsonElement el, string prop)
        {
            if (el.ValueKind != System.Text.Json.JsonValueKind.Object) return string.Empty;
            foreach (var p in el.EnumerateObject())
            {
                if (string.Equals(p.Name, prop, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                    return (p.Value.GetString() ?? string.Empty).Trim();
            }
            return string.Empty;
        }

        /// <summary>
        /// Crash recovery: resets any InProgress outbox rows left behind by an
        /// unexpected app exit back to Pending so they are safely retried.
        /// </summary>
        public static async Task RecoverInterruptedAsync(CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured) return;
            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return;

                var stuck = await db.SyncOutbox
                    .Where(x => x.Status == SyncStatus.InProgress)
                    .ToListAsync(ct);

                if (stuck.Count == 0) return;
                foreach (var item in stuck)
                {
                    item.Status = SyncStatus.Pending;
                    item.LastError = string.IsNullOrWhiteSpace(item.LastError)
                        ? "Recovered after unexpected shutdown."
                        : item.LastError;
                }
                await db.SaveChangesAsync(ct);
            }
            catch
            {
                // Non-fatal on startup
            }
        }

        public static async Task<List<PendingSyncMutation>> LoadPendingAsync(
            CancellationToken cancellationToken = default,
            bool ignoreBackoff = false)
        {
            if (!LocalUnitOfWork.IsConfigured)
                return new List<PendingSyncMutation>();

            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken))
                    return new List<PendingSyncMutation>();

                int? tenantId = UserSession.TenantId;
                DateTime now = DateTime.UtcNow;

                var candidates = await db.SyncOutbox
                    .Where(x => (x.Status == SyncStatus.Pending || x.Status == SyncStatus.Failed)
                        && (!tenantId.HasValue || x.TenantId == null || x.TenantId == tenantId.Value))
                    .OrderBy(x => x.OccurredAt)
                    .Take(MaxBatchSize)
                    .ToListAsync(cancellationToken);

                var eligible = new List<domain.Entities.Tenant.Synchronization.SyncOutbox>();
                foreach (var item in candidates)
                {
                    if (!ignoreBackoff && item.Status == SyncStatus.Failed && item.LastAttemptAt.HasValue)
                    {
                        double backoffSeconds = Math.Min(300.0, 5.0 * Math.Pow(2.0, Math.Max(0, item.RetryCount - 1)));
                        if (now < item.LastAttemptAt.Value.AddSeconds(backoffSeconds))
                            continue;
                    }
                    item.Status = SyncStatus.InProgress;
                    item.LastAttemptAt = now;
                    eligible.Add(item);
                }

                if (eligible.Count > 0)
                {
                    await db.SaveChangesAsync(cancellationToken);
                }

                return eligible.Select(x => new PendingSyncMutation
                {
                    EventId = x.EventId,
                    EntitySyncId = x.EntitySyncId,
                    EntityName = x.EntityName,
                    Operation = x.Operation,
                    PayloadJson = x.PayloadJson,
                    OccurredAtUtc = x.OccurredAt,
                    RetryCount = x.RetryCount,
                    LastError = x.LastError,
                    RelativeUrl = string.Empty,
                    HttpMethod = "POST"
                }).ToList();
            }
            catch
            {
                return new List<PendingSyncMutation>();
            }
        }

        public static async Task MarkSyncedAsync(
            IEnumerable<Guid> eventIds,
            CancellationToken cancellationToken = default)
        {
            var ids = eventIds.Distinct().ToList();
            if (ids.Count == 0 || !LocalUnitOfWork.IsConfigured)
                return;

            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                var records = await db.SyncOutbox
                    .Where(x => ids.Contains(x.EventId))
                    .ToListAsync(cancellationToken);

                foreach (var record in records)
                {
                    record.Status = SyncStatus.Synced;
                    record.ProcessedAt = DateTime.UtcNow;
                    record.LastError = null;
                }

                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // The event remains pending and will be retried on the next run.
            }
        }

        public static async Task RecordFailuresAsync(
            IEnumerable<(Guid EventId, string Error)> failures,
            CancellationToken cancellationToken = default)
        {
            var items = failures?
                .Where(x => x.EventId != Guid.Empty)
                .GroupBy(x => x.EventId)
                .Select(g => g.First())
                .ToList() ?? new List<(Guid EventId, string Error)>();

            if (items.Count == 0 || !LocalUnitOfWork.IsConfigured)
                return;

            try
            {
                var ids = items.Select(x => x.EventId).ToList();
                await using var db = LocalUnitOfWork.CreateContext();
                var records = await db.SyncOutbox
                    .Where(x => ids.Contains(x.EventId))
                    .ToListAsync(cancellationToken);
                var errors = items.ToDictionary(x => x.EventId, x => x.Error ?? "Sync failed.");
                var now = DateTime.UtcNow;

                foreach (var record in records)
                {
                    record.RetryCount++;
                    record.LastAttemptAt = now;
                    record.Status = SyncStatus.Failed;
                    string err = errors[record.EventId];
                    record.LastError = err.Length <= 1000 ? err : err.Substring(0, 1000);
                }

                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Non-fatal
            }
        }
    }
}
#endif
