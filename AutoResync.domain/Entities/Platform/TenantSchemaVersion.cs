using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public class TenantSchemaVersion : BaseEntity
{
    public int TenantId { get; set; }
    public string MigrationId { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public bool IsSuccess { get; set; } = true;
    public string? Notes { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
