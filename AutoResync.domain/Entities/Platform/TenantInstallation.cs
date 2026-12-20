using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public sealed class TenantInstallation : BaseEntity
{
    public int TenantId { get; set; }
    public string InstallationId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string AgentVersion { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenAtUtc { get; set; }
    public DateTime? LastSyncAtUtc { get; set; }
    public string? LocalSchemaVersion { get; set; }
    public DateTime? RevokedAtUtc { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
