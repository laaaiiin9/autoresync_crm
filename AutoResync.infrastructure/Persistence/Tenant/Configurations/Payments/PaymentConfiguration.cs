using AutoResync.domain.Entities.Tenant.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Payments;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReferenceNumber).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.VoidOrRefundReason).HasMaxLength(500);

        builder.HasIndex(x => x.ReferenceNumber).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status, x.PaidAt });
    }
}

public sealed class PaymentDetailConfiguration : IEntityTypeConfiguration<PaymentDetail>
{
    public void Configure(EntityTypeBuilder<PaymentDetail> builder)
    {
        builder.ToTable("PaymentDetails");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Description).IsRequired().HasMaxLength(300);
        builder.HasIndex(x => x.PaymentId);
    }
}

public sealed class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
{
    public void Configure(EntityTypeBuilder<Receipt> builder)
    {
        builder.ToTable("Receipts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.ReceiptNumber).IsUnique();
        builder.HasIndex(x => x.PaymentId).IsUnique();

        builder.HasOne(x => x.Payment)
            .WithOne(p => p.Receipt)
            .HasForeignKey<Receipt>(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
