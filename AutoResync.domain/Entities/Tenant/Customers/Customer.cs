using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Vehicles;

namespace AutoResync.domain.Entities.Tenant.Customers;

public class Customer : SyncableEntity
{
    public int BranchId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;

    public Branch Branch { get; set; } = null!;
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<CustomerInquiry> Inquiries { get; set; } = new List<CustomerInquiry>();
    public ICollection<CustomerFeedback> FeedbackEntries { get; set; } = new List<CustomerFeedback>();
}
