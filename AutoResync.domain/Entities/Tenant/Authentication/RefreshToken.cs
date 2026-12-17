using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Authentication;

public class RefreshToken : BaseEntity
{
    public int UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? DeviceName { get; set; }

    public User User { get; set; } = null!;
}
