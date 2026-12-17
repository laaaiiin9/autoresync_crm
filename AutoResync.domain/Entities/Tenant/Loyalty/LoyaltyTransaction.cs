using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Payments;

namespace AutoResync.domain.Entities.Tenant.Loyalty;

public class LoyaltyTransaction : BaseEntity
{
    public int CustomerLoyaltyAccountId { get; set; }
    public int? PaymentId { get; set; }
    public string TransactionType { get; set; } = string.Empty; // Earned, Redeemed, Adjusted
    public int Points { get; set; }
    public string? Remarks { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public CustomerLoyaltyAccount CustomerLoyaltyAccount { get; set; } = null!;
    public Payment? Payment { get; set; }
}
