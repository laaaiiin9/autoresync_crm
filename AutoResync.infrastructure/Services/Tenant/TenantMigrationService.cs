using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Services.Tenant;

/// <summary>
/// Creates tenant databases on demand and applies TenantDbContext Code-First Migrations.
/// </summary>
public sealed class TenantMigrationService : ITenantMigrationService
{
    public async Task<IReadOnlyList<string>> ApplyMigrationsAsync(
        string connectionString,
        CancellationToken cancellationToken = default)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"))
            .Options;

        await using var tenantDb = new TenantDbContext(options);

        // MigrateAsync creates the SQL Server database if it does not exist and applies all pending migrations.
        await tenantDb.Database.MigrateAsync(cancellationToken);

        var applied = await tenantDb.Database.GetAppliedMigrationsAsync(cancellationToken);
        return applied.ToList();
    }
}
