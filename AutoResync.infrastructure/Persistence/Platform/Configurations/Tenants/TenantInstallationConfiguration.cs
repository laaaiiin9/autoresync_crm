using AutoResync.domain.Entities.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Platform.Configurations.Tenants;

public sealed class TenantInstallationConfiguration
    : IEntityTypeConfiguration<TenantInstallation>
{
    public void Configure(EntityTypeBuilder<TenantInstallation> builder)
    {
        builder.ToTable("TenantInstallations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InstallationId)
            .IsRequired()
            .HasMaxLength(150);
        builder.Property(x => x.DeviceName)
            .IsRequired()
            .HasMaxLength(200);
        builder.Property(x => x.AgentVersion)
            .IsRequired()
            .HasMaxLength(50);
        builder.Property(x => x.LocalSchemaVersion)
            .HasMaxLength(150);

        builder.HasIndex(x => new { x.TenantId, x.InstallationId })
            .IsUnique();

        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
