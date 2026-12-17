using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Entities.Tenant.Branches;

namespace AutoResync.domain.Entities.Tenant.Notifications;

public class Notification : SyncableEntity
{
    public int? BranchId { get; set; }
    public int? RecipientUserId { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string DeliveryStatus { get; set; } = "QueuedLocally"; // QueuedLocally, Delivered, Failed

    public Branch? Branch { get; set; }
    public User? RecipientUser { get; set; }
}
