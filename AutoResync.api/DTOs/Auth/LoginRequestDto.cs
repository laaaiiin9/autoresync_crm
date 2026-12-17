using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Auth;

/// <summary>
/// Unified login request for both Super Admin and Tenant users.
/// Notice: NO TenantCode or CompanyCode field is accepted or required.
/// </summary>
public sealed class LoginRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? DeviceName { get; set; }
}
