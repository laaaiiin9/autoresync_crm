using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Loyalty;

public class LoyaltyProgram : SyncableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal PointsPerCurrencyUnit { get; set; } = 1m;
    public decimal CurrencyValuePerPoint { get; set; } = 1m;
    public int MinimumRedeemablePoints { get; set; } = 100;
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? ValidUntil { get; set; }
    public string? BiBasis { get; set; }
    public string? BiFinding { get; set; }
    public string? ExpectedOutcome { get; set; }
    public string ApprovalStatus { get; set; } = "Approved"; // Pending | Approved | Rejected
    public string? ProposedByName { get; set; }
    public int? ApprovedByUserId { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovalRemarks { get; set; }
    public bool IsActive { get; set; } = true;
}
