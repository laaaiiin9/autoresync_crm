using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

/// <summary>
/// Stores server-side tenant database metadata and protected connection strings.
/// Never exposed to desktop clients or logs.
/// </summary>
public class TenantDatabaseConnection : BaseEntity
{
    public int TenantId { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public string ServerHost { get; set; } = string.Empty;
    public string EncryptedConnectionString { get; set; } = string.Empty;
    public bool IsProvisioned { get; set; }
    public DateTime? ProvisionedAt { get; set; }
    public string CurrentSchemaVersion { get; set; } = string.Empty;

    public Tenant Tenant { get; set; } = null!;
}
