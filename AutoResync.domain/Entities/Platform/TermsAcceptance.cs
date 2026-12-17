using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public class TermsAcceptance : BaseEntity
{
    public int TenantId { get; set; }
    public int TermsVersionId { get; set; }
    public int AcceptedByUserId { get; set; }
    public string AcceptedByEmail { get; set; } = string.Empty;
    public DateTime AcceptedAt { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public TermsVersion TermsVersion { get; set; } = null!;
}
