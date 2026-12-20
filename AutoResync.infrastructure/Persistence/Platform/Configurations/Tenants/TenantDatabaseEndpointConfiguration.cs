using AutoResync.domain.Entities.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Platform.Configurations.Tenants;

public sealed class TenantDatabaseEndpointConfiguration
    : IEntityTypeConfiguration<TenantDatabaseEndpoint>
{
    public void Configure(EntityTypeBuilder<TenantDatabaseEndpoint> builder)
    {
        builder.ToTable("TenantDatabaseEndpoints");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DatabaseName).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ServerHost).IsRequired().HasMaxLength(256);
        builder.Property(x => x.EncryptedConnectionString).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.CurrentSchemaVersion).HasMaxLength(150);

        builder.HasIndex(x => new { x.TenantId, x.Environment }).IsUnique();
        builder.HasIndex(x => x.DatabaseName).IsUnique();

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
