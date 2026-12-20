namespace AutoResync.domain.Interfaces.Services;

/// <summary>
/// Initializes a tenant's designated local SQL Server database and applies
/// the immutable LocalDbContext migration chain.
/// </summary>
public interface ILocalDatabaseProvisioningService
{
    Task<IReadOnlyList<string>> ApplyMigrationsAsync(
        string connectionString,
        CancellationToken cancellationToken = default);
}
