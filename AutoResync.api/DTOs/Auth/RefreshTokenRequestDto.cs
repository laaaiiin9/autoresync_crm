using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Auth;

public sealed class RefreshTokenRequestDto
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;

    public string? DeviceName { get; set; }
}
