using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Customers;

public class CustomerFeedback : SyncableEntity
{
    public int BranchId { get; set; }
    public int CustomerId { get; set; }
    public int? RepairJobId { get; set; }
    public int? AssignedEmployeeId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Category { get; set; } = "Feedback";
    public bool IsComplaint { get; set; }
    public int? Rating { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Comments { get; set; } = string.Empty;
    public FeedbackStatus Status { get; set; } = FeedbackStatus.Open;
    public string? ResolutionNotes { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public RepairJob? RepairJob { get; set; }
    public Employee? AssignedEmployee { get; set; }
}
