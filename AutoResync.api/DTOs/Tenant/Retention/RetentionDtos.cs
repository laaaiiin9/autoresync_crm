using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Retention;

public sealed class DiscountPromotionDto
{
    public int Id { get; set; }
    public string PromoCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "Percentage";
    public decimal DiscountValue { get; set; }
    public decimal? MinimumSpend { get; set; }
    public string EligibilityCriteria { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public int TimesApplied { get; set; }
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

public sealed class SaveDiscountPromotionRequestDto
{
    [Required, MaxLength(50)] public string PromoCode { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Description { get; set; }
    [Required, MaxLength(30)] public string DiscountType { get; set; } = "Percentage";
    [Range(0.01, 1000000)] public decimal DiscountValue { get; set; }
    public decimal? MinimumSpend { get; set; }
    [Required, MaxLength(500)] public string EligibilityCriteria { get; set; } = "All Customers";
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? ValidUntil { get; set; }
    [MaxLength(150)] public string? BiBasis { get; set; }
    [MaxLength(1500)] public string? BiFinding { get; set; }
    [MaxLength(1000)] public string? ExpectedOutcome { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ApplyDiscountRequestDto
{
    [Required] public int RepairJobId { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}

public sealed class ApplyDiscountResponseDto
{
    public string JobNumber { get; set; } = string.Empty;
    public string PromoCode { get; set; } = string.Empty;
    public decimal DiscountAmount { get; set; }
    public decimal UpdatedTotalCost { get; set; }
}

public sealed class RetentionStrategyDocDto
{
    public int Id { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string StrategyType { get; set; } = string.Empty;
    public string BiSource { get; set; } = string.Empty;
    public string BiFinding { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? LinkedProgramOrPromo { get; set; }
    public string? ExpectedOutcome { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DocumentedByEmail { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class SaveRetentionStrategyDocRequestDto
{
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [Required, MaxLength(80)] public string StrategyType { get; set; } = "Loyalty Program";
    [Required, MaxLength(40)] public string BiSource { get; set; } = "Graph";
    [Required, MaxLength(1000)] public string BiFinding { get; set; } = string.Empty;
    [Required, MaxLength(1500)] public string Reason { get; set; } = string.Empty;
    [MaxLength(200)] public string? LinkedProgramOrPromo { get; set; }
    [MaxLength(1000)] public string? ExpectedOutcome { get; set; }
    [Required, MaxLength(40)] public string Status { get; set; } = "Active";
}

public sealed class RetentionLogEntryDto
{
    public int Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}

public sealed class CreateRetentionLogNoteRequestDto
{
    [Required, MaxLength(120)] public string StrategyType { get; set; } = "BI Retention Note";
    [Required, MaxLength(400)] public string BiFinding { get; set; } = string.Empty;
    [Required, MaxLength(1000)] public string Reason { get; set; } = string.Empty;
}

public sealed class RetentionBiSnapshotDto
{
    public decimal ReturningCustomerRatePercent { get; set; }
    public int ReturningCustomersCount { get; set; }
    public int OneTimeCustomersCount { get; set; }
    public int TotalCustomersCount { get; set; }
    public int InactiveCustomers90DaysCount { get; set; }
    public decimal Sales30Days { get; set; }
    public int OpenComplaintsCount { get; set; }
    public decimal AverageRating { get; set; }
}

public sealed class JobDiscountEligibilityResponseDto
{
    public int RepairJobId { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int CompletedVisits { get; set; }
    public int? DaysSinceLastVisit { get; set; }
    public int LoyaltyPointsBalance { get; set; }
    public decimal JobTotalCost { get; set; }
    public List<DiscountEligibilityItemDto> Promotions { get; set; } = new();
}

public sealed class DiscountEligibilityItemDto
{
    public int DiscountId { get; set; }
    public string PromoCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DiscountDisplay { get; set; } = string.Empty;
    public string EligibilityCriteria { get; set; } = string.Empty;
    public bool IsEligible { get; set; }
    public string Reason { get; set; } = string.Empty;
    public decimal EstimatedDiscountAmount { get; set; }
}

public sealed class EmailCampaignResultDto
{
    public string CampaignName { get; set; } = string.Empty;
    public int EligibleCount { get; set; }
    public int SentCount { get; set; }
    public int SkippedNoEmailCount { get; set; }
    public int FailedCount { get; set; }
    public bool SmtpConfigured { get; set; }
    public string SummaryMessage { get; set; } = string.Empty;
}
