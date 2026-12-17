using AutoResync.domain.Entities.Platform;

namespace AutoResync.api.Repositories.Authentication;

/// <summary>
/// Data-access repository for Platform-level Authentication lookups (PlatformUsers,
/// Tenants, Subscriptions, TermsVersions, TermsAcceptances, PlatformSettings).
/// </summary>
public interface IAuthRepository
{
    Task<PlatformUser?> GetPlatformUserByIdAsync(int userId, CancellationToken ct = default);
    Task<Tenant?> GetTenantWithConnectionAsync(int tenantId, CancellationToken ct = default);
    Task<Subscription?> GetLatestTenantSubscriptionAsync(int tenantId, CancellationToken ct = default);
    Task<TermsVersion?> GetLatestPublishedTermsAsync(CancellationToken ct = default);
    Task<bool> HasTenantAcceptedTermsAsync(int tenantId, int termsVersionId, CancellationToken ct = default);
    Task<Dictionary<string, string>> GetPlatformSettingsAsync(CancellationToken ct = default);
    Task SavePlatformChangesAsync(CancellationToken ct = default);
}
