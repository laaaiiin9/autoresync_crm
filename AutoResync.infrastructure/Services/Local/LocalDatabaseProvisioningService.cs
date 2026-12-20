using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Local.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Services.Local;

/// <summary>
/// Creates and initializes a tenant's local SQL Server/SQL Server Express
/// database. The connection string is supplied by the local installation
/// configuration and is never resolved from a client-supplied tenant id.
/// </summary>
public sealed class LocalDatabaseProvisioningService : ILocalDatabaseProvisioningService
{
    public async Task<IReadOnlyList<string>> ApplyMigrationsAsync(
        string connectionString,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException(
                "A local database connection string is required.",
                nameof(connectionString));
        }

        var options = new DbContextOptionsBuilder<LocalDbContext>()
            .UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
            .Options;

        await using var localDb = new LocalDbContext(options);

        // MigrateAsync creates the configured local database when permitted
        // by the SQL Server account and applies only pending migrations.
        await localDb.Database.MigrateAsync(cancellationToken);

        var applied = await localDb.Database
            .GetAppliedMigrationsAsync(cancellationToken);

        return applied.ToList();
    }
}
