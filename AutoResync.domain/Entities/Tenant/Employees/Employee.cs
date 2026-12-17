using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Entities.Tenant.Branches;

namespace AutoResync.domain.Entities.Tenant.Employees;

public class Employee : SyncableEntity
{
    public int? UserId { get; set; }
    public int BranchId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; } = true;

    public User? User { get; set; }
    public Branch Branch { get; set; } = null!;
}
