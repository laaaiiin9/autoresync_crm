using AutoResync.domain.Entities.Tenant.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Inquiries;

public sealed class CustomerInquiryConfiguration : IEntityTypeConfiguration<CustomerInquiry>
{
    public void Configure(EntityTypeBuilder<CustomerInquiry> builder)
    {
        builder.ToTable("CustomerInquiries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReferenceNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ContactName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.ContactNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ContactEmail).HasMaxLength(256);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => x.ReferenceNumber).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status });
    }
}
