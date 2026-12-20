#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.domain.Enums;
using AutoResync.Services.Sync;
using AutoResync.infrastructure.Persistence.Local.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public static class LocalEfOutboxStore
    {
        public static int GetPendingCount()
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return 0;

            try
            {
                using var db = CreateContext();
                return db.SyncOutbox.Count(x => x.Status == SyncStatus.Pending);
            }
            catch
            {
                return 0;
            }
        }

        public static async Task<List<PendingSyncMutation>> LoadPendingAsync(
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return new List<PendingSyncMutation>();

            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken))
                    return new List<PendingSyncMutation>();

                return await db.SyncOutbox
                    .AsNoTracking()
                    .Where(x => x.Status == SyncStatus.Pending)
                    .OrderBy(x => x.OccurredAt)
                    .Select(x => new PendingSyncMutation
                    {
                        EventId = x.EventId,
                        EntitySyncId = x.EntitySyncId,
                        EntityName = x.EntityName,
                        Operation = x.Operation,
                        PayloadJson = x.PayloadJson,
                        OccurredAtUtc = x.OccurredAt,
                        RelativeUrl = string.Empty,
                        HttpMethod = "POST"
                    })
                    .ToListAsync(cancellationToken);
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
            if (ids.Count == 0 || string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return;

            try
            {
                await using var db = CreateContext();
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

            if (items.Count == 0 || string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return;

            try
            {
                var ids = items.Select(x => x.EventId).ToList();
                await using var db = CreateContext();
                var records = await db.SyncOutbox
                    .Where(x => ids.Contains(x.EventId))
                    .ToListAsync(cancellationToken);
                var errors = items.ToDictionary(x => x.EventId, x => x.Error ?? "Sync failed.");

                foreach (var record in records)
                {
                    record.RetryCount++;
                    if (errors.TryGetValue(record.EventId, out string error))
                        record.LastError = error.Length > 900 ? error.Substring(0, 900) : error;
                }

                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Failure metadata is best-effort; the pending event still remains queued.
            }
        }

        private static LocalDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(
                    AppSettings.LocalDatabaseConnection,
                    sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;
            return new LocalDbContext(options);
        }
    }
}
#endif
