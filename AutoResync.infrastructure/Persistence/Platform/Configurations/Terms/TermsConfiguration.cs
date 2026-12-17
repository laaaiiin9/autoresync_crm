using AutoResync.domain.Entities.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Platform.Configurations.Terms;

public sealed class TermsVersionConfiguration : IEntityTypeConfiguration<TermsVersion>
{
    public void Configure(EntityTypeBuilder<TermsVersion> builder)
    {
        builder.ToTable("TermsVersions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.VersionNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Content).IsRequired();

        builder.HasIndex(x => x.VersionNumber).IsUnique();
    }
}

public sealed class TermsAcceptanceConfiguration : IEntityTypeConfiguration<TermsAcceptance>
{
    public void Configure(EntityTypeBuilder<TermsAcceptance> builder)
    {
        builder.ToTable("TermsAcceptances");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.AcceptedByEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => new { x.TenantId, x.TermsVersionId }).IsUnique();
    }
}
