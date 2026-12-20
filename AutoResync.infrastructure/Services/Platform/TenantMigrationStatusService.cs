using System.Data.Common;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Services.Platform;

public sealed class TenantMigrationStatusService : ITenantMigrationStatusService
{
    private readonly ITenantConnectionResolver _connectionResolver;

    public TenantMigrationStatusService(ITenantConnectionResolver connectionResolver)
    {
        _connectionResolver = connectionResolver;
    }

    public async Task<TenantMigrationStatusResult> GetStatusAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        var connectionString = await _connectionResolver
            .GetConnectionStringAsync(tenantId, cancellationToken);

        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"))
            .Options;

        try
        {
            await using var tenantDb = new TenantDbContext(options);
            var applied = (await tenantDb.Database
                .GetAppliedMigrationsAsync(cancellationToken))
                .ToList();
            var pending = (await tenantDb.Database
                .GetPendingMigrationsAsync(cancellationToken))
                .ToList();

            return new TenantMigrationStatusResult(
                IsReachable: true,
                CurrentMigration: applied.LastOrDefault(),
                AppliedMigrations: applied,
                PendingMigrations: pending,
                CheckedAtUtc: DateTime.UtcNow,
                Error: null);
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            return new TenantMigrationStatusResult(
                IsReachable: false,
                CurrentMigration: null,
                AppliedMigrations: Array.Empty<string>(),
                PendingMigrations: Array.Empty<string>(),
                CheckedAtUtc: DateTime.UtcNow,
                Error: "Tenant migration status could not be read.");
        }
    }
}
