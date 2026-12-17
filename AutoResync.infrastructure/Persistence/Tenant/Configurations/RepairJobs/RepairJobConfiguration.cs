using AutoResync.domain.Entities.Tenant.RepairJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoResync.infrastructure.Persistence.Tenant.Configurations.RepairJobs;

public sealed class RepairJobConfiguration : IEntityTypeConfiguration<RepairJob>
{
    public void Configure(EntityTypeBuilder<RepairJob> builder)
    {
        builder.ToTable("RepairJobs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ReportedIssue).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.InspectionNotes).HasMaxLength(2000);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);

        builder.HasIndex(x => x.JobNumber).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status });
        builder.HasIndex(x => x.CreatedAt);
    }
}

public sealed class RepairJobAssignmentConfiguration : IEntityTypeConfiguration<RepairJobAssignment>
{
    public void Configure(EntityTypeBuilder<RepairJobAssignment> builder)
    {
        builder.ToTable("RepairJobAssignments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.RepairJobId, x.IsCurrent });
        builder.HasIndex(x => x.MechanicEmployeeId);
    }
}

public sealed class RepairJobServiceConfiguration : IEntityTypeConfiguration<RepairJobService>
{
    public void Configure(EntityTypeBuilder<RepairJobService> builder)
    {
        builder.ToTable("RepairJobServices");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ServiceCategory).IsRequired().HasMaxLength(100);
        builder.Property(x => x.ServiceName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasIndex(x => x.RepairJobId);
        builder.HasIndex(x => x.ServiceCategory);
    }
}

public sealed class RepairApprovalConfiguration : IEntityTypeConfiguration<RepairApproval>
{
    public void Configure(EntityTypeBuilder<RepairApproval> builder)
    {
        builder.ToTable("RepairApprovals");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestedWork).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.ApprovalStatus).IsRequired().HasMaxLength(50);
        builder.Property(x => x.CustomerRemarks).HasMaxLength(1000);

        builder.HasIndex(x => x.RepairJobId);
    }
}

public sealed class RepairStatusHistoryConfiguration : IEntityTypeConfiguration<RepairStatusHistory>
{
    public void Configure(EntityTypeBuilder<RepairStatusHistory> builder)
    {
        builder.ToTable("RepairStatusHistory");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.HasIndex(x => new { x.RepairJobId, x.ChangedAt });
    }
}
