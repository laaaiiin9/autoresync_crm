using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

public sealed class TenantDatabaseEndpoint : BaseEntity
{
    public int TenantId { get; set; }
    public DatabaseEnvironment Environment { get; set; } = DatabaseEnvironment.Cloud;
    public string DatabaseName { get; set; } = string.Empty;
    public string ServerHost { get; set; } = string.Empty;
    public string EncryptedConnectionString { get; set; } = string.Empty;
    public bool IsProvisioned { get; set; }
    public DateTime? ProvisionedAt { get; set; }
    public string CurrentSchemaVersion { get; set; } = string.Empty;

    public Tenant Tenant { get; set; } = null!;
}
