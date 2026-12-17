using AutoResync.domain.Entities.Platform;
using TenantEntity = AutoResync.domain.Entities.Platform.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Platform.Configurations.Tenants;

public sealed class TenantConfiguration : IEntityTypeConfiguration<TenantEntity>
{
    public void Configure(EntityTypeBuilder<TenantEntity> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CompanyName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.CompanyCode).IsRequired().HasMaxLength(50);
        builder.Property(x => x.BusinessEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.ContactNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(500);
        builder.Property(x => x.SuspensionReason).HasMaxLength(500);

        builder.HasIndex(x => x.CompanyCode).IsUnique();
        builder.HasIndex(x => x.BusinessEmail).IsUnique();
    }
}

public sealed class TenantDatabaseConnectionConfiguration : IEntityTypeConfiguration<TenantDatabaseConnection>
{
    public void Configure(EntityTypeBuilder<TenantDatabaseConnection> builder)
    {
        builder.ToTable("TenantDatabaseConnections");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DatabaseName).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ServerHost).IsRequired().HasMaxLength(256);
        builder.Property(x => x.EncryptedConnectionString).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.CurrentSchemaVersion).HasMaxLength(150);

        builder.HasIndex(x => x.TenantId).IsUnique();
        builder.HasIndex(x => x.DatabaseName).IsUnique();

        builder.HasOne(x => x.Tenant)
            .WithOne(t => t.DatabaseConnection)
            .HasForeignKey<TenantDatabaseConnection>(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TenantProvisioningLogConfiguration : IEntityTypeConfiguration<TenantProvisioningLog>
{
    public void Configure(EntityTypeBuilder<TenantProvisioningLog> builder)
    {
        builder.ToTable("TenantProvisioningLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StepName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Message).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.ExecutedAt });
    }
}

public sealed class TenantSchemaVersionConfiguration : IEntityTypeConfiguration<TenantSchemaVersion>
{
    public void Configure(EntityTypeBuilder<TenantSchemaVersion> builder)
    {
        builder.ToTable("TenantSchemaVersions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.MigrationId).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.MigrationId }).IsUnique();
    }
}
