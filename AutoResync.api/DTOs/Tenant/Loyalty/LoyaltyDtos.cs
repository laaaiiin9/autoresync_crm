using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Loyalty;

public sealed class LoyaltyProgramDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal PointsPerCurrencyUnit { get; set; }
    public decimal CurrencyValuePerPoint { get; set; }
    public int MinimumRedeemablePoints { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public string? BiBasis { get; set; }
    public string? BiFinding { get; set; }
    public string? ExpectedOutcome { get; set; }
    public string ApprovalStatus { get; set; } = "Approved";
    public string? ProposedByName { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovalRemarks { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class SaveLoyaltyProgramRequestDto
{
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Description { get; set; }
    [Range(0.01, 1000)] public decimal PointsPerCurrencyUnit { get; set; } = 0.01m;
    [Range(0.01, 1000)] public decimal CurrencyValuePerPoint { get; set; } = 1m;
    [Range(1, 100000)] public int MinimumRedeemablePoints { get; set; } = 100;
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? ValidUntil { get; set; }
    [MaxLength(150)] public string? BiBasis { get; set; }
    [MaxLength(1500)] public string? BiFinding { get; set; }
    [MaxLength(1000)] public string? ExpectedOutcome { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ReviewProposalRequestDto
{
    public bool Approve { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
}

public sealed class LoyaltyPointsActionDto
{
    [Required] public int CustomerId { get; set; }
    [Required] public int LoyaltyProgramId { get; set; }
    public int? RepairJobId { get; set; }
    [Range(1, 1000000)] public int Points { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}

public sealed class CustomerLoyaltyBalanceDto
{
    public int CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int LoyaltyProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public int PointsBalance { get; set; }
    public int LifetimePointsEarned { get; set; }
    public int LifetimePointsRedeemed { get; set; }
    public int TotalVisits { get; set; }
    public int ReturnVisits => TotalVisits > 1 ? TotalVisits - 1 : 0;
    public string ReturnIndicator => $"{ReturnVisits}x";
    public DateTime? LastActivityAt { get; set; }
}
