using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Branches;

public sealed class BranchDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveBranchRequestDto
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Code { get; set; }

    [Required, MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class BranchQueryDto
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class BranchPlanLimitDto
{
    public string PlanName { get; set; } = "Standard";
    public int CurrentActiveBranches { get; set; }
    public int MaxBranches { get; set; }
    public int RemainingBranches => Math.Max(0, MaxBranches - CurrentActiveBranches);
    public bool CanAddMore => CurrentActiveBranches < MaxBranches;
}
