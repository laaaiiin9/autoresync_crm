using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

public class Subscription : SoftDeletableEntity
{
    public int TenantId { get; set; }
    public int SubscriptionPlanId { get; set; }
    public BillingPeriod BillingPeriod { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Pending;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal PriceAmount { get; set; }
    public bool AutoRenew { get; set; }
    public string? Notes { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
    public ICollection<SubscriptionPayment> Payments { get; set; } = new List<SubscriptionPayment>();
    public ICollection<SubscriptionHistory> History { get; set; } = new List<SubscriptionHistory>();
}
