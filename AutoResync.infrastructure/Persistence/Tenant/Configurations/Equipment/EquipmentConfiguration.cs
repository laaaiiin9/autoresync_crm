using AutoResync.domain.Entities.Tenant.Equipment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.Equipment;

public sealed class EquipmentConfiguration : IEntityTypeConfiguration<domain.Entities.Tenant.Equipment.Equipment>
{
    public void Configure(EntityTypeBuilder<domain.Entities.Tenant.Equipment.Equipment> builder)
    {
        builder.ToTable("Equipment");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EquipmentCode).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.SerialNumber).HasMaxLength(100);
        builder.Property(x => x.Condition).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => x.EquipmentCode).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status });
    }
}

public sealed class EquipmentRequestConfiguration : IEntityTypeConfiguration<EquipmentRequest>
{
    public void Configure(EntityTypeBuilder<EquipmentRequest> builder)
    {
        builder.ToTable("EquipmentRequests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Purpose).HasMaxLength(500);
        builder.Property(x => x.ReviewRemarks).HasMaxLength(500);

        builder.HasIndex(x => x.RequestNumber).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status });
    }
}

public sealed class EquipmentRequestItemConfiguration : IEntityTypeConfiguration<EquipmentRequestItem>
{
    public void Configure(EntityTypeBuilder<EquipmentRequestItem> builder)
    {
        builder.ToTable("EquipmentRequestItems");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.EquipmentRequestId);
    }
}

public sealed class EquipmentTransactionConfiguration : IEntityTypeConfiguration<EquipmentTransaction>
{
    public void Configure(EntityTypeBuilder<EquipmentTransaction> builder)
    {
        builder.ToTable("EquipmentTransactions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TransactionType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ConditionNotes).HasMaxLength(500);

        builder.HasIndex(x => new { x.EquipmentId, x.OccurredAt });
    }
}

public sealed class EquipmentMaintenanceConfiguration : IEntityTypeConfiguration<EquipmentMaintenance>
{
    public void Configure(EntityTypeBuilder<EquipmentMaintenance> builder)
    {
        builder.ToTable("EquipmentMaintenance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.MaintenanceType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => new { x.EquipmentId, x.PerformedAt });
    }
}
