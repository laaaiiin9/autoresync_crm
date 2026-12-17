using AutoResync.domain.Entities.Platform;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Repositories.Authentication;

public sealed class AuthRepository : IAuthRepository
{
    private readonly PlatformDbContext _platformDb;

    public AuthRepository(PlatformDbContext platformDb)
    {
        _platformDb = platformDb;
    }

    public Task<PlatformUser?> GetPlatformUserByIdAsync(int userId, CancellationToken ct = default)
    {
        return _platformDb.PlatformUsers
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
    }

    public Task<Tenant?> GetTenantWithConnectionAsync(int tenantId, CancellationToken ct = default)
    {
        return _platformDb.Tenants
            .Include(t => t.DatabaseConnection)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, ct);
    }

    public Task<Subscription?> GetLatestTenantSubscriptionAsync(int tenantId, CancellationToken ct = default)
    {
        return _platformDb.Subscriptions
            .Where(s => s.TenantId == tenantId && !s.IsDeleted)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct);
    }

    public Task<TermsVersion?> GetLatestPublishedTermsAsync(CancellationToken ct = default)
    {
        return _platformDb.TermsVersions
            .AsNoTracking()
            .Where(t => t.IsPublished && !t.IsArchived && !t.IsDeleted)
            .OrderByDescending(t => t.PublishedAt)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> HasTenantAcceptedTermsAsync(int tenantId, int termsVersionId, CancellationToken ct = default)
    {
        return _platformDb.TermsAcceptances
            .AsNoTracking()
            .AnyAsync(a => a.TenantId == tenantId && a.TermsVersionId == termsVersionId, ct);
    }

    public async Task<Dictionary<string, string>> GetPlatformSettingsAsync(CancellationToken ct = default)
    {
        return await _platformDb.PlatformSettings
            .AsNoTracking()
            .ToDictionaryAsync(s => s.SettingKey, s => s.SettingValue, StringComparer.OrdinalIgnoreCase, ct);
    }

    public Task SavePlatformChangesAsync(CancellationToken ct = default)
    {
        return _platformDb.SaveChangesAsync(ct);
    }
}
