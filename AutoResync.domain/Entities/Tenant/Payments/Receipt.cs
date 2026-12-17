using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Payments;

public class Receipt : BaseEntity, ISynchronizable
{
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public DateTime? LastSyncedAt { get; set; }

    public int PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public bool IsVoided { get; set; }

    public Payment Payment { get; set; } = null!;
}
