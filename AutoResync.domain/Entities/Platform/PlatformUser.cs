using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Platform;

public class PlatformUser : SoftDeletableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RoleName { get; set; } = "SuperAdmin";
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndsAt { get; set; }
}
