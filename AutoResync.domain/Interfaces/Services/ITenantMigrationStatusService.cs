namespace AutoResync.domain.Interfaces.Services;

public sealed record TenantMigrationStatusResult(
    bool IsReachable,
    string? CurrentMigration,
    IReadOnlyList<string> AppliedMigrations,
    IReadOnlyList<string> PendingMigrations,
    DateTime CheckedAtUtc,
    string? Error);

public interface ITenantMigrationStatusService
{
    Task<TenantMigrationStatusResult> GetStatusAsync(
        int tenantId,
        CancellationToken cancellationToken = default);
}
