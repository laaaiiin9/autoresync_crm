using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

public class SubscriptionHistory : BaseEntity
{
    public int SubscriptionId { get; set; }
    public SubscriptionStatus PreviousStatus { get; set; }
    public SubscriptionStatus NewStatus { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Subscription Subscription { get; set; } = null!;
}
