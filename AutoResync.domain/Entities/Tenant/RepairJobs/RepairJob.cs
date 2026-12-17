using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Entities.Tenant.Vehicles;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.RepairJobs;

public class RepairJob : SyncableEntity
{
    public int BranchId { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public string ReportedIssue { get; set; } = string.Empty;
    public string? InspectionNotes { get; set; }
    public RepairJobStatus Status { get; set; } = RepairJobStatus.Pending;
    public decimal EstimatedCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public ICollection<RepairJobAssignment> Assignments { get; set; } = new List<RepairJobAssignment>();
    public ICollection<RepairJobService> Services { get; set; } = new List<RepairJobService>();
    public ICollection<RepairApproval> Approvals { get; set; } = new List<RepairApproval>();
    public ICollection<RepairStatusHistory> StatusHistory { get; set; } = new List<RepairStatusHistory>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
