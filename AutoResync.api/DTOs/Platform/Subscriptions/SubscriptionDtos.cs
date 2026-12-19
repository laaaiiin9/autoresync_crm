using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Platform.Subscriptions;

public sealed class SubscriptionPlanDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal MonthlyPrice { get; set; }
    public decimal QuarterlyPrice { get; set; }
    public decimal YearlyPrice { get; set; }
    public int MaxBranches { get; set; }
    public int MaxUsers { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class SaveSubscriptionPlanRequestDto
{
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(50)] public string? Code { get; set; }
    [MaxLength(1000)] public string? Description { get; set; }
    [Range(0, 10000000)] public decimal MonthlyPrice { get; set; }
    [Range(0, 10000000)] public decimal QuarterlyPrice { get; set; }
    [Range(0, 10000000)] public decimal YearlyPrice { get; set; }
    [Range(1, 1000)] public int MaxBranches { get; set; } = 1;
    [Range(1, 10000)] public int MaxUsers { get; set; } = 10;
    public bool IsActive { get; set; } = true;
}

public sealed class SubscriptionDto
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int SubscriptionPlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string BillingPeriod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal PriceAmount { get; set; }
    public bool AutoRenew { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class CreateSubscriptionRequestDto
{
    [Required] public int TenantId { get; set; }
    [Required] public int SubscriptionPlanId { get; set; }
    [Required] public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
    public bool AutoRenew { get; set; } = true;
    [MaxLength(1000)] public string? Notes { get; set; }
}

public sealed class RecordSubscriptionPaymentRequestDto
{
    [Range(0.01, 100000000)] public decimal Amount { get; set; }
    [Required] public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;
    [MaxLength(500)] public string? Notes { get; set; }
}

public sealed class ChangeSubscriptionPlanRequestDto
{
    [Required] public int SubscriptionPlanId { get; set; }
    [Required] public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
    public bool AutoRenew { get; set; } = true;
    [MaxLength(1000)] public string? Notes { get; set; }
}

public sealed class SubscriptionPaymentHistoryDto
{
    public int Id { get; set; }
    public int SubscriptionId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string BillingPeriod { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
    public string? Notes { get; set; }
}
