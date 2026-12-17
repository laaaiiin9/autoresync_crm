using AutoResync.domain.Entities.Tenant.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Local.Configurations;

public sealed class OfflineSessionCacheConfiguration : IEntityTypeConfiguration<OfflineSessionCache>
{
    public void Configure(EntityTypeBuilder<OfflineSessionCache> builder)
    {
        builder.ToTable("OfflineSessionCache");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(x => x.RolesJson).IsRequired();
        builder.Property(x => x.PermissionsJson).IsRequired();
        builder.Property(x => x.BranchIdsJson).IsRequired();

        builder.HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.TenantUserId });
    }
}
