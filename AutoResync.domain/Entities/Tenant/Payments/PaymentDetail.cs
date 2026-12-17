using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Payments;

public class PaymentDetail : BaseEntity
{
    public int PaymentId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public Payment Payment { get; set; } = null!;
}
