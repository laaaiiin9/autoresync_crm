using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

/// <summary>
/// Central trusted account directory enabling unified login without a tenant code.
/// Enforces globally unique NormalizedEmail across Platform and all Tenant accounts.
/// </summary>
public class AccountDirectory : BaseEntity
{
    public string NormalizedEmail { get; set; } = string.Empty;
    public AccountScope AccountScope { get; set; }
    public int? PlatformUserId { get; set; }
    public int? TenantId { get; set; }
    public int? TenantUserId { get; set; }
    public bool IsActive { get; set; } = true;

    public PlatformUser? PlatformUser { get; set; }
    public Tenant? Tenant { get; set; }
}
