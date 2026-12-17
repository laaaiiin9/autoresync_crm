using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Customers;

public sealed class CustomerDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string? Email { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public int VehicleCount { get; set; }
    public int LoyaltyPoints { get; set; }
    public int TotalVisits { get; set; }
    public int ReturnVisits => TotalVisits > 1 ? TotalVisits - 1 : 0;
    public string ReturnIndicator => $"{ReturnVisits}x";
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveCustomerRequestDto
{
    [Required]
    public int BranchId { get; set; }

    [MaxLength(50)]
    public string? CustomerCode { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class CustomerQueryDto
{
    public string? Search { get; set; }
    public int? BranchId { get; set; }
    public bool? IsActive { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
