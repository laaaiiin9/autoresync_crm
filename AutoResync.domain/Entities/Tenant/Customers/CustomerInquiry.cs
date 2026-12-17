using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Customers;

public class CustomerInquiry : SyncableEntity
{
    public int BranchId { get; set; }
    public int? CustomerId { get; set; }
    public int? AssignedEmployeeId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public InquiryStatus Status { get; set; } = InquiryStatus.New;
    public string? Remarks { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime? LastFollowedUpAt { get; set; }
    public int FollowUpCount { get; set; }
    public int? ConvertedRepairJobId { get; set; }

    public Branch Branch { get; set; } = null!;
    public Customer? Customer { get; set; }
    public Employee? AssignedEmployee { get; set; }
}
