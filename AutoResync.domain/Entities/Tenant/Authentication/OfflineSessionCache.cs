using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Authentication;

/// <summary>
/// Securely provisioned local cache for offline authentication (LocalDbContext).
/// Enforces tenant/branch scope, cached permissions, and expiration/revocation policies.
/// </summary>
public class OfflineSessionCache : BaseEntity
{
    public int TenantId { get; set; }
    public int TenantUserId { get; set; }
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RolesJson { get; set; } = "[]";
    public string PermissionsJson { get; set; } = "[]";
    public string BranchIdsJson { get; set; } = "[]";
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime LastVerifiedOnlineAtUtc { get; set; } = DateTime.UtcNow;
}
