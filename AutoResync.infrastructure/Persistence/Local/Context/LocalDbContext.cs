using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.infrastructure.Persistence.Local.Configurations;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Local.Context;

/// <summary>
/// Local SQL Server Express database context for offline-first shop operations.
/// Mirrors the TenantDbContext operational schema and adds local-only tables
/// such as OfflineSessionCache with an independent local migration history.
/// </summary>
public class LocalDbContext : TenantDbContext
{
    public LocalDbContext(DbContextOptions<LocalDbContext> options) : base(options)
    {
    }

    public DbSet<OfflineSessionCache> OfflineSessionCache => Set<OfflineSessionCache>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new OfflineSessionCacheConfiguration());
    }
}
