using AutoResync.domain.Entities.Platform;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Repositories.Tenants;

public sealed class TenantRepository : ITenantRepository
{
    private readonly PlatformDbContext _platformDb;

    public TenantRepository(PlatformDbContext platformDb)
    {
        _platformDb = platformDb;
    }

    public IQueryable<Tenant> Query(bool includeArchived)
    {
        return includeArchived
            ? _platformDb.Tenants.IgnoreQueryFilters()
            : _platformDb.Tenants.AsQueryable();
    }

    public Task<Tenant?> GetByIdWithDetailsAsync(int id, bool ignoreQueryFilters = false, CancellationToken ct = default)
    {
        var query = ignoreQueryFilters
            ? _platformDb.Tenants.IgnoreQueryFilters()
            : _platformDb.Tenants.AsQueryable();

        return query
            .Include(t => t.DatabaseConnection)
            .Include(t => t.ProvisioningLogs)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public Task<bool> BusinessEmailExistsAsync(string normalizedEmail, int excludeTenantId, CancellationToken ct = default)
    {
        return _platformDb.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Id != excludeTenantId && t.BusinessEmail.ToLower() == normalizedEmail, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        return _platformDb.SaveChangesAsync(ct);
    }
}
