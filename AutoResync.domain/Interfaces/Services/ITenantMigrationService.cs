namespace AutoResync.domain.Interfaces.Services;

public interface ITenantMigrationService
{
    /// <summary>
    /// Creates the tenant database if needed, applies all pending TenantDbContext EF Core migrations,
    /// and returns the list of applied migration IDs.
    /// </summary>
    Task<IReadOnlyList<string>> ApplyMigrationsAsync(
        string connectionString,
        CancellationToken cancellationToken = default);
}
