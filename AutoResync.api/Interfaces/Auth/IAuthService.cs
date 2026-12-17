using AutoResync.api.DTOs.Auth;

namespace AutoResync.api.Interfaces.Auth;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> RefreshTenantTokenAsync(int tenantId, RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
    Task LogoutTenantAsync(int tenantId, int userId, string? refreshToken, CancellationToken cancellationToken = default);
    Task AcceptTermsAsync(int tenantId, int termsVersionId, int? userId, string? email, string? ipAddress, CancellationToken cancellationToken = default);
}
