using AutoResync.domain.Entities.Platform;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Repositories.PlatformUsers;

public sealed class PlatformUserRepository : IPlatformUserRepository
{
    private readonly PlatformDbContext _platformDb;

    public PlatformUserRepository(PlatformDbContext platformDb)
    {
        _platformDb = platformDb;
    }

    public IQueryable<PlatformUser> Query(bool includeArchived)
    {
        return includeArchived
            ? _platformDb.PlatformUsers.IgnoreQueryFilters()
            : _platformDb.PlatformUsers.AsQueryable();
    }

    public Task<PlatformUser?> GetByIdAsync(int id, bool ignoreQueryFilters = false, CancellationToken ct = default)
    {
        var query = ignoreQueryFilters
            ? _platformDb.PlatformUsers.IgnoreQueryFilters()
            : _platformDb.PlatformUsers.AsQueryable();

        return query.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task AddAsync(PlatformUser user, CancellationToken ct = default)
    {
        _platformDb.PlatformUsers.Add(user);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        return _platformDb.SaveChangesAsync(ct);
    }
}
