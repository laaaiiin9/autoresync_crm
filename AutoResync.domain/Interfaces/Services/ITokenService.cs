using AutoResync.domain.Enums;

namespace AutoResync.domain.Interfaces.Services;

public sealed record TokenPayload(
    int UserId,
    string Email,
    string FullName,
    AccountScope AccountScope,
    int? TenantId,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<int> BranchIds);

public sealed record GeneratedTokenResult(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    string RefreshTokenHash,
    DateTime RefreshTokenExpiresAtUtc);

public interface ITokenService
{
    GeneratedTokenResult GenerateTokens(TokenPayload payload);
    string HashToken(string rawToken);
}
