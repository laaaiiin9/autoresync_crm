namespace AutoResync.domain.Interfaces.Services;

public sealed record TenantDatabaseHealthResult(
    bool IsReachable,
    string DatabaseName,
    string ServerHost,
    DateTime CheckedAtUtc,
    long? ElapsedMilliseconds,
    string? Error);

public interface ITenantDatabaseHealthService
{
    Task<TenantDatabaseHealthResult> CheckAsync(
        int tenantId,
        CancellationToken cancellationToken = default);
}
