namespace AutoResync.domain.Interfaces.Services;

public sealed record OfflineAuthResult(
    bool Succeeded,
    string? ErrorMessage,
    int? TenantId,
    int? UserId,
    string? Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<int> BranchIds);

public interface IOfflineAuthService
{
    Task CacheVerifiedSessionAsync(
        int tenantId,
        int tenantUserId,
        string email,
        string passwordHash,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions,
        IReadOnlyList<int> branchIds,
        TimeSpan validityPeriod,
        CancellationToken cancellationToken = default);

    Task<OfflineAuthResult> AuthenticateOfflineAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task RevokeCachedSessionAsync(string email, CancellationToken cancellationToken = default);
}
