using AutoResync.domain.Entities.Tenant.Retention;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Retention;

public sealed class DiscountPromotionConfiguration : IEntityTypeConfiguration<DiscountPromotion>
{
    public void Configure(EntityTypeBuilder<DiscountPromotion> builder)
    {
        builder.ToTable("DiscountPromotions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PromoCode).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.DiscountType).IsRequired().HasMaxLength(30);
        builder.Property(x => x.EligibilityCriteria).IsRequired().HasMaxLength(500);

        builder.HasIndex(x => x.PromoCode).IsUnique();
    }
}

public sealed class RetentionStrategyDocConfiguration : IEntityTypeConfiguration<RetentionStrategyDoc>
{
    public void Configure(EntityTypeBuilder<RetentionStrategyDoc> builder)
    {
        builder.ToTable("RetentionStrategyDocs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReferenceCode).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.StrategyType).IsRequired().HasMaxLength(80);
        builder.Property(x => x.BiSource).IsRequired().HasMaxLength(40);
        builder.Property(x => x.BiFinding).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(1500);
        builder.Property(x => x.LinkedProgramOrPromo).HasMaxLength(200);
        builder.Property(x => x.ExpectedOutcome).HasMaxLength(1000);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(40);
        builder.Property(x => x.DocumentedByEmail).HasMaxLength(256);

        builder.HasIndex(x => x.ReferenceCode).IsUnique();
    }
}
