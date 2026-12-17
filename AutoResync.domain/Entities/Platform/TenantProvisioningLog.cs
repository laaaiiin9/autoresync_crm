using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public class TenantProvisioningLog : BaseEntity
{
    public int TenantId { get; set; }
    public string StepName { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;

    public Tenant Tenant { get; set; } = null!;
}
