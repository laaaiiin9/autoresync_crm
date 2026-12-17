using AutoResync.domain.Entities.Tenant.Branches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Branches;

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ContactNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Email).HasMaxLength(256);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}
