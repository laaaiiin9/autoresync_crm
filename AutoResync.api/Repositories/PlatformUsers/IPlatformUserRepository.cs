using AutoResync.domain.Entities.Platform;

namespace AutoResync.api.Repositories.PlatformUsers;

public interface IPlatformUserRepository
{
    IQueryable<PlatformUser> Query(bool includeArchived);
    Task<PlatformUser?> GetByIdAsync(int id, bool ignoreQueryFilters = false, CancellationToken ct = default);
    Task AddAsync(PlatformUser user, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
