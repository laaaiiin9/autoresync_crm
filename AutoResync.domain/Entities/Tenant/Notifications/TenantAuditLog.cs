using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Notifications;

public class TenantAuditLog : BaseEntity
{
    public int? BranchId { get; set; }
    public int? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
