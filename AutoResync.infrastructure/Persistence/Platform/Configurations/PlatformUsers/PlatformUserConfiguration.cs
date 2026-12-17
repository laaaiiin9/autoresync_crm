using AutoResync.domain.Entities.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Platform.Configurations.PlatformUsers;

public sealed class PlatformUserConfiguration : IEntityTypeConfiguration<PlatformUser>
{
    public void Configure(EntityTypeBuilder<PlatformUser> builder)
    {
        builder.ToTable("PlatformUsers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(x => x.RoleName).IsRequired().HasMaxLength(100);

        builder.HasIndex(x => x.NormalizedEmail).IsUnique();
    }
}

public sealed class AccountDirectoryConfiguration : IEntityTypeConfiguration<AccountDirectory>
{
    public void Configure(EntityTypeBuilder<AccountDirectory> builder)
    {
        builder.ToTable("AccountDirectory");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(256);

        // Enforces globally unique normalized login email across Platform and all Tenant accounts.
        builder.HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.TenantUserId });

        builder.HasOne(x => x.PlatformUser)
            .WithMany()
            .HasForeignKey(x => x.PlatformUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PlatformSettingConfiguration : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.ToTable("PlatformSettings");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SettingKey).IsRequired().HasMaxLength(150);
        builder.Property(x => x.SettingValue).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasIndex(x => x.SettingKey).IsUnique();
    }
}

public sealed class PlatformAuditLogConfiguration : IEntityTypeConfiguration<PlatformAuditLog>
{
    public void Configure(EntityTypeBuilder<PlatformAuditLog> builder)
    {
        builder.ToTable("PlatformAuditLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActorEmail).HasMaxLength(256);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(150);
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.Details).HasMaxLength(2000);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.OccurredAt);
    }
}
