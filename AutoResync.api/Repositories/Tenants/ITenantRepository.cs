using AutoResync.domain.Entities.Platform;

namespace AutoResync.api.Repositories.Tenants;

public interface ITenantRepository
{
    IQueryable<Tenant> Query(bool includeArchived);
    Task<Tenant?> GetByIdWithDetailsAsync(int id, bool ignoreQueryFilters = false, CancellationToken ct = default);
    Task<bool> BusinessEmailExistsAsync(string normalizedEmail, int excludeTenantId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
