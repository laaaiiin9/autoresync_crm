using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Tenant.Payments;

public sealed class PaymentDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int RepairJobId { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    public decimal Amount { get; set; }
    public decimal RemainingBalance { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
    public string? Notes { get; set; }
    public string? VoidOrRefundReason { get; set; }
    public DateTime? VoidedOrRefundedAt { get; set; }
}

public sealed class SalesHistoryItemDto
{
    public int PaymentId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string? Details { get; set; }
}

public sealed class RecordPaymentRequestDto
{
    [Required] public int BranchId { get; set; }
    [Required] public int CustomerId { get; set; }
    [Required] public int RepairJobId { get; set; }
    [Range(0.01, 100000000)] public decimal Amount { get; set; }
    [Required] public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    [MaxLength(500)] public string? Notes { get; set; }
}

public sealed class VoidOrRefundPaymentRequestDto
{
    [Required, MaxLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed class PaymentQueryDto
{
    public string? Search { get; set; }
    public PaymentMethod? Method { get; set; }
    public PaymentStatus? Status { get; set; }
    public int? BranchId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
