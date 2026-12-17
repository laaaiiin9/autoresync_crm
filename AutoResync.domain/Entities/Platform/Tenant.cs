using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

public class Tenant : SoftDeletableEntity
{
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyCode { get; set; } = string.Empty;
    public string BusinessEmail { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public TenantStatus Status { get; set; } = TenantStatus.PendingProvisioning;
    public DateTime? ActivatedAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public string? SuspensionReason { get; set; }

    public TenantDatabaseConnection? DatabaseConnection { get; set; }
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<TermsAcceptance> TermsAcceptances { get; set; } = new List<TermsAcceptance>();
    public ICollection<TenantProvisioningLog> ProvisioningLogs { get; set; } = new List<TenantProvisioningLog>();
    public ICollection<TenantSchemaVersion> SchemaVersions { get; set; } = new List<TenantSchemaVersion>();
}
