using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Retention;

/// <summary>
/// Represents a promotional discount strategy created by management (often in response
/// to BI findings) with eligibility criteria and validity dates.
/// </summary>
public class DiscountPromotion : SyncableEntity
{
    public string PromoCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "Percentage"; // Percentage | FixedAmount
    public decimal DiscountValue { get; set; }
    public decimal? MinimumSpend { get; set; }
    public string EligibilityCriteria { get; set; } = "All Customers";
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? ValidUntil { get; set; }
    public int TimesApplied { get; set; }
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
