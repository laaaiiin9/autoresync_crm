using System;
using System.Collections.Generic;

namespace AutoResync.DTOs.Tenant
{
    public sealed class BranchDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Address { get; set; }
        public string ContactNumber { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : (IsActive ? "Active" : "Inactive"); } }
    }

    public sealed class BranchPlanLimitDto
    {
        public string PlanName { get; set; }
        public int CurrentActiveBranches { get; set; }
        public int MaxBranches { get; set; }
        public int RemainingBranches { get; set; }
        public bool CanAddMore { get; set; }
    }

    public sealed class EmployeeDto
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public string EmployeeCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName { get { return ((FirstName ?? "") + " " + (LastName ?? "")).Trim(); } }
        public string Email { get; set; }
        public string ContactNumber { get; set; }
        public string Position { get; set; }
        public string Specialization { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : (IsActive ? "Active" : "Inactive"); } }
    }

    public sealed class CustomerDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public string CustomerCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName { get { return ((FirstName ?? "") + " " + (LastName ?? "")).Trim(); } }
        public string Email { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public int VehicleCount { get; set; }
        public int LoyaltyPoints { get; set; }
        public int TotalVisits { get; set; }
        public int ReturnVisits { get; set; }
        public string ReturnIndicator { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : (IsActive ? "Active" : "Archived"); } }
    }

    public sealed class VehicleDto
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string PlateNumber { get; set; }
        public string Make { get; set; }
        public string Model { get; set; }
        public int Year { get; set; }
        public string VehicleType { get; set; }
        public string Color { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : (IsActive ? "Active" : "Archived"); } }
    }

    public sealed class InquiryDto
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public int BranchId { get; set; }
        public int? CustomerId { get; set; }
        public string ReferenceNumber { get; set; }
        public string ContactName { get; set; }
        public string ContactNumber { get; set; }
        public string ContactEmail { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
        public DateTime? FollowUpDate { get; set; }
        public DateTime? LastFollowedUpAt { get; set; }
        public int FollowUpCount { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : Status; } }
        public string ConvertedDisplay { get { return CustomerId.HasValue ? "Converted" : "Pending"; } }
        public string FollowUpDisplay
        {
            get
            {
                if (FollowUpCount == 0 && !FollowUpDate.HasValue) return "None";
                string next = FollowUpDate.HasValue ? "Next: " + FollowUpDate.Value.ToString("MMMM dd, yyyy") : "Logged";
                return string.Format("{0} ({1}x)", next, FollowUpCount);
            }
        }
    }

    public sealed class RepairJobDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int VehicleId { get; set; }
        public string PlateNumber { get; set; }
        public string VehicleSummary { get; set; }
        public string JobNumber { get; set; }
        public string ReportedIssue { get; set; }
        public string InspectionNotes { get; set; }
        public string Status { get; set; }
        public string LatestRemarks { get; set; }
        public string RemarksDisplay { get { return string.IsNullOrWhiteSpace(LatestRemarks) ? "-" : LatestRemarks; } }
        public decimal EstimatedCost { get; set; }
        public decimal TotalCost { get; set; }
        public string AssignedMechanicName { get; set; }
        public string AssignedMechanicPerformance { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<RepairJobServiceItemDto> Services { get; set; } = new List<RepairJobServiceItemDto>();
        public string StatusDisplay { get { return IsDeleted ? "Archived" : Status; } }
    }

    public sealed class RepairJobServiceItemDto
    {
        public int Id { get; set; }
        public string ServiceCategory { get; set; }
        public string ServiceName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class MechanicWorkloadDetailDto
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string BranchName { get; set; }
        public string Specialization { get; set; }
        public int ActiveAssignedJobs { get; set; }
        public int CompletedJobs { get; set; }
        public double CompletionRate { get; set; }
        public double? AverageRating { get; set; }
        public string PerformanceIndicator { get; set; }
        public string Availability { get; set; }
        public string CompletionRateDisplay { get { return CompletionRate.ToString("0") + "%"; } }
        public string RatingDisplay { get { return AverageRating.HasValue ? AverageRating.Value.ToString("0.0") + " \u2605" : "No ratings"; } }
    }

    public sealed class EquipmentDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public string EquipmentCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Condition { get; set; }
        public string Status { get; set; }
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class EquipmentRequestDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string RequestNumber { get; set; }
        public int RequestedByEmployeeId { get; set; }
        public string RequestedByName { get; set; }
        public int? RepairJobId { get; set; }
        public string Status { get; set; }
        public string Purpose { get; set; }
        public string ReviewRemarks { get; set; }
        public DateTime RequestedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string ReturnedAtDisplay { get { return ReturnedAt.HasValue ? ReturnedAt.Value.ToString("MMMM dd, yyyy") : "-"; } }
        public int TotalItems { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class PaymentDto
    {
        public int Id { get; set; }
        public string BranchName { get; set; }
        public string CustomerName { get; set; }
        public string JobNumber { get; set; }
        public string ReferenceNumber { get; set; }
        public string ReceiptNumber { get; set; }
        public decimal Amount { get; set; }
        public decimal RemainingBalance { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public DateTime PaidAt { get; set; }
    }

    public sealed class SalesHistoryItemDto
    {
        public int PaymentId { get; set; }
        public string ReferenceNumber { get; set; }
        public string ReceiptNumber { get; set; }
        public string JobNumber { get; set; }
        public string CustomerName { get; set; }
        public string BranchName { get; set; }
        public string EventType { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime EventDate { get; set; }
        public string Details { get; set; }
    }

    public sealed class TenantAuditLogItemDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        public string ActorEmail { get; set; }
        public string Action { get; set; }
        public string EntityName { get; set; }
        public string EntityId { get; set; }
        public string Details { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    public sealed class TenantSubscriptionPaymentItemDto
    {
        public string ReferenceNumber { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public DateTime PaidAt { get; set; }
    }

    public sealed class TenantSubscriptionInfoDto
    {
        public string CompanyName { get; set; }
        public string PlanName { get; set; }
        public string PlanCode { get; set; }
        public string PlanDescription { get; set; }
        public string BillingPeriod { get; set; }
        public string Status { get; set; }
        public decimal PriceAmount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int DaysRemaining { get; set; }
        public int ActiveBranches { get; set; }
        public int MaxBranches { get; set; }
        public int ActiveUsers { get; set; }
        public int MaxUsers { get; set; }
        public List<string> IncludedFeatures { get; set; }
        public List<TenantSubscriptionPaymentItemDto> RecentPayments { get; set; }
    }

    public sealed class EmailCampaignResultDto
    {
        public string CampaignName { get; set; }
        public int EligibleCount { get; set; }
        public int SentCount { get; set; }
        public int SkippedNoEmailCount { get; set; }
        public int FailedCount { get; set; }
        public bool SmtpConfigured { get; set; }
        public string SummaryMessage { get; set; }
    }

    public sealed class FeedbackDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ReferenceNumber { get; set; }
        public string Category { get; set; }
        public bool IsComplaint { get; set; }
        public int? Rating { get; set; }
        public string Subject { get; set; }
        public string Comments { get; set; }
        public string Status { get; set; }
        public string ResolutionNotes { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class LoyaltyProgramDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal PointsPerCurrencyUnit { get; set; }
        public decimal CurrencyValuePerPoint { get; set; }
        public int MinimumRedeemablePoints { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime? ValidUntil { get; set; }
        public string BiBasis { get; set; }
        public string BiFinding { get; set; }
        public string ExpectedOutcome { get; set; }
        public string ApprovalStatus { get; set; }
        public string ProposedByName { get; set; }
        public string ApprovedByName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string ApprovalRemarks { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public string CreatedDateDisplay { get { return CreatedAt == DateTime.MinValue ? "-" : CreatedAt.ToString("MMMM dd, yyyy"); } }
        public string ValidUntilDisplay { get { return ValidUntil.HasValue ? ValidUntil.Value.ToString("MMMM dd, yyyy") : "No Expiry"; } }
        public string StatusDisplay
        {
            get
            {
                if (IsDeleted) return "Archived";
                if (string.Equals(ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)) return "Pending Approval";
                if (string.Equals(ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)) return "Rejected";
                return IsActive ? "Active" : "Inactive";
            }
        }
    }

    public sealed class CustomerLoyaltyBalanceDto
    {
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public int LoyaltyProgramId { get; set; }
        public string ProgramName { get; set; }
        public int PointsBalance { get; set; }
        public int LifetimePointsEarned { get; set; }
        public int LifetimePointsRedeemed { get; set; }
        public int TotalVisits { get; set; }
        public int ReturnVisits { get; set; }
        public string ReturnIndicator { get; set; }
        public DateTime? LastActivityAt { get; set; }
    }

    public sealed class DiscountPromotionDto
    {
        public int Id { get; set; }
        public string PromoCode { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal? MinimumSpend { get; set; }
        public string EligibilityCriteria { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime? ValidUntil { get; set; }
        public int TimesApplied { get; set; }
        public string BiBasis { get; set; }
        public string BiFinding { get; set; }
        public string ExpectedOutcome { get; set; }
        public string ApprovalStatus { get; set; }
        public string ProposedByName { get; set; }
        public string ApprovedByName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string ApprovalRemarks { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public string DiscountDisplay { get { return DiscountType == "Percentage" ? DiscountValue.ToString("0.##") + "%" : "\u20B1" + DiscountValue.ToString("N2"); } }
        public string CreatedDateDisplay { get { return CreatedAt == DateTime.MinValue ? "-" : CreatedAt.ToString("MMMM dd, yyyy"); } }
        public string ValidUntilDisplay { get { return ValidUntil.HasValue ? ValidUntil.Value.ToString("MMMM dd, yyyy") : "No Expiry"; } }
        public string StatusDisplay
        {
            get
            {
                if (IsDeleted) return "Archived";
                if (string.Equals(ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)) return "Pending Approval";
                if (string.Equals(ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)) return "Rejected";
                return IsActive ? "Active" : "Inactive";
            }
        }
    }

    public sealed class EmployeeAccountInfoDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeFullName { get; set; }
        public string RoleName { get; set; }
        public bool HasLoginAccount { get; set; }
        public string CurrentEmail { get; set; }
        public bool IsLockedOut { get; set; }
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
        public string JobNumber { get; set; }
        public string CustomerName { get; set; }
        public int CompletedVisits { get; set; }
        public int? DaysSinceLastVisit { get; set; }
        public int LoyaltyPointsBalance { get; set; }
        public decimal JobTotalCost { get; set; }
        public List<DiscountEligibilityItemDto> Promotions { get; set; }
    }

    public sealed class DiscountEligibilityItemDto
    {
        public int DiscountId { get; set; }
        public string PromoCode { get; set; }
        public string Name { get; set; }
        public string DiscountDisplay { get; set; }
        public string EligibilityCriteria { get; set; }
        public bool IsEligible { get; set; }
        public string Reason { get; set; }
        public decimal EstimatedDiscountAmount { get; set; }
        public string StatusLabel { get { return IsEligible ? "✅ ELIGIBLE" : "❌ NOT ELIGIBLE"; } }
        public string EstimatedDiscountDisplay { get { return IsEligible ? ("-\u20B1" + EstimatedDiscountAmount.ToString("N2")) : "-"; } }
    }

    public sealed class ApplyDiscountResponseDto
    {
        public string JobNumber { get; set; }
        public string PromoCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal UpdatedTotalCost { get; set; }
    }

    public sealed class RetentionStrategyDocDto
    {
        public int Id { get; set; }
        public string ReferenceCode { get; set; }
        public string Title { get; set; }
        public string StrategyType { get; set; }
        public string BiSource { get; set; }
        public string BiFinding { get; set; }
        public string Reason { get; set; }
        public string LinkedProgramOrPromo { get; set; }
        public string ExpectedOutcome { get; set; }
        public string Status { get; set; }
        public string DocumentedByEmail { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public string StatusDisplay { get { return IsDeleted ? "Archived" : Status; } }
    }

    public sealed class RetentionLogEntryDto
    {
        public int Id { get; set; }
        public DateTime OccurredAt { get; set; }
        public string ActorEmail { get; set; }
        public string Action { get; set; }
        public string Reference { get; set; }
        public string Details { get; set; }
    }

    public sealed class NotificationDto
    {
        public int Id { get; set; }
        public string NotificationType { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public string DeliveryStatus { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
