#if NET
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    /// <summary>
    /// Centralized local-first Unit of Work for LocalDbContext.
    /// Ensures every business mutation and its SyncOutbox queue entry commit
    /// atomically in the same local SQL Server transaction.
    /// </summary>
    public static class LocalUnitOfWork
    {
        public static string ConnectionString => AppSettings.LocalDatabaseConnection;

        public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

        public static LocalDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(ConnectionString, sql =>
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;
            return new LocalDbContext(options);
        }

        public static async Task<bool> CanConnectAsync(CancellationToken ct = default)
        {
            if (!IsConfigured) return false;
            try
            {
                await using var db = CreateContext();
                return await db.Database.CanConnectAsync(ct);
            }
            catch
            {
                return false;
            }
        }

        public static void EnqueueOutbox(
            LocalDbContext db,
            string entityName,
            Guid entitySyncId,
            string operation,
            object payload)
        {
            db.SyncOutbox.Add(new SyncOutbox
            {
                EventId = Guid.NewGuid(),
                TenantId = UserSession.TenantId,
                EntityName = entityName,
                EntitySyncId = entitySyncId == Guid.Empty ? Guid.NewGuid() : entitySyncId,
                Operation = operation,
                PayloadJson = JsonSerializer.Serialize(payload),
                Status = SyncStatus.Pending,
                OccurredAt = DateTime.UtcNow,
                CreatedBy = UserSession.UserId
            });
        }

        /// <summary>
        /// Runs a local business mutation + outbox enqueue inside a single SQL transaction.
        /// Notifies CloudSyncManager after commit so the background worker picks it up immediately.
        /// </summary>
        public static async Task<bool> ExecuteWithOutboxAsync(
            Func<LocalDbContext, Task<bool>> work,
            CancellationToken ct = default)
        {
            if (!IsConfigured) return false;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return false;

                await using var tx = await db.Database.BeginTransactionAsync(ct);
                bool ok = await work(db);
                if (!ok)
                {
                    await tx.RollbackAsync(ct);
                    return false;
                }

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
#endif
