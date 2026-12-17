using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Employees;

public sealed class EmployeeDto
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public string? RoleName { get; set; }
}

public sealed class CreateEmployeeRequestDto
{
    [Required]
    public int BranchId { get; set; }

    [MaxLength(50)]
    public string? EmployeeCode { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Position { get; set; }

    [MaxLength(150)]
    public string? Specialization { get; set; }

    public DateTime HireDate { get; set; } = DateTime.UtcNow.Date;
    public bool CreateUserAccount { get; set; }
    public string? RoleName { get; set; }
    public string? InitialPassword { get; set; }
}

public sealed class UpdateEmployeeRequestDto
{
    [Required]
    public int BranchId { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Position { get; set; }

    [MaxLength(150)]
    public string? Specialization { get; set; }

    [MaxLength(100)]
    public string? RoleName { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class EmployeeQueryDto
{
    public string? Search { get; set; }
    public int? BranchId { get; set; }
    public string? Position { get; set; }
    public string? RoleName { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class EmployeeAccountInfoDto
{
    public int EmployeeId { get; set; }
    public string EmployeeFullName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool HasLoginAccount { get; set; }
    public string CurrentEmail { get; set; } = string.Empty;
    public bool IsLockedOut { get; set; }
}

public sealed class RecoverEmployeeAccountRequestDto
{
    [EmailAddress, MaxLength(256)]
    public string? NewEmail { get; set; }

    [MinLength(8), MaxLength(128)]
    public string? NewPassword { get; set; }
}
