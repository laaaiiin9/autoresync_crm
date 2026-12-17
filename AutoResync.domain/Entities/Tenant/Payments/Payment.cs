using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Payments;

/// <summary>
/// Financial payment transaction. Preserves financial integrity:
/// never silently edited or deleted; use authorized Void/Refund workflows with audit history.
/// </summary>
public class Payment : BaseEntity, ISynchronizable
{
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public DateTime? LastSyncedAt { get; set; }

    public int BranchId { get; set; }
    public int CustomerId { get; set; }
    public int RepairJobId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public string? VoidOrRefundReason { get; set; }
    public DateTime? VoidedOrRefundedAt { get; set; }

    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public RepairJob RepairJob { get; set; } = null!;
    public Receipt? Receipt { get; set; }
    public ICollection<PaymentDetail> Details { get; set; } = new List<PaymentDetail>();
}
