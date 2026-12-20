#if NET
using System;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.Services.Session;
using AutoResync.infrastructure.Persistence.Local.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    /// <summary>
    /// Persists this desktop node's pull checkpoint inside the tenant's local CRM
    /// database so restarting the application does not replay the whole cloud.
    /// </summary>
    public static class LocalSyncStateStore
    {
        public static string NodeIdentifier => Environment.MachineName;

        public static async Task<DateTime?> GetPullCheckpointAsync(
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return null;

            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken))
                    return null;

                var meta = await db.SyncMetadata
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.NodeIdentifier == NodeIdentifier, cancellationToken);

                return meta?.LastPullCheckpointUtc;
            }
            catch
            {
                return null;
            }
        }

        public static async Task SaveSuccessAsync(
            DateTime checkpointUtc,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return;

            try
            {
                await using var db = CreateContext();
                var meta = await db.SyncMetadata
                    .FirstOrDefaultAsync(x => x.NodeIdentifier == NodeIdentifier, cancellationToken);

                if (meta == null)
                {
                    meta = new SyncMetadata
                    {
                        NodeIdentifier = NodeIdentifier,
                        CreatedBy = UserSession.UserId
                    };
                    db.SyncMetadata.Add(meta);
                }

                meta.LastPullCheckpointUtc = checkpointUtc;
                meta.LastSyncStatus = "Synced";
                meta.LastError = null;
                meta.UpdatedBy = UserSession.UserId;
                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Checkpoint persistence failure must not crash the UI; the
                // next sync will simply retry from the last saved checkpoint.
            }
        }

        public static async Task SaveFailureAsync(
            string error,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection))
                return;

            try
            {
                await using var db = CreateContext();
                var meta = await db.SyncMetadata
                    .FirstOrDefaultAsync(x => x.NodeIdentifier == NodeIdentifier, cancellationToken);

                if (meta == null)
                {
                    meta = new SyncMetadata
                    {
                        NodeIdentifier = NodeIdentifier,
                        CreatedBy = UserSession.UserId
                    };
                    db.SyncMetadata.Add(meta);
                }

                meta.LastSyncStatus = "Failed";
                meta.LastError = Truncate(error, 1000);
                meta.UpdatedBy = UserSession.UserId;
                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Non-fatal; the in-memory status still reflects the failure.
            }
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value;
            return value.Substring(0, maxLength);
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
