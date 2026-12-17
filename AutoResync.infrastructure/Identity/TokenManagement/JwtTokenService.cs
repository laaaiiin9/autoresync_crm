using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AutoResync.domain.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AutoResync.infrastructure.Identity.TokenManagement;

public sealed class JwtTokenService : ITokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public GeneratedTokenResult GenerateTokens(TokenPayload payload)
    {
        var issuer = _configuration["JwtSettings:Issuer"] ?? "AutoResync.Api";
        var audience = _configuration["JwtSettings:Audience"] ?? "AutoResync.Desktop";
        var secretKey = _configuration["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured.");

        var accessMinutes = int.TryParse(_configuration["JwtSettings:AccessTokenExpirationMinutes"], out var m) && m > 0 ? m : 60;
        var refreshDays = int.TryParse(_configuration["JwtSettings:RefreshTokenExpirationDays"], out var d) && d > 0 ? d : 7;

        var now = DateTime.UtcNow;
        var accessExpires = now.AddMinutes(accessMinutes);
        var refreshExpires = now.AddDays(refreshDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, payload.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, payload.UserId.ToString()),
            new(JwtRegisteredClaimNames.Email, payload.Email),
            new(ClaimTypes.Name, payload.FullName),
            new("account_scope", payload.AccountScope.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (payload.TenantId.HasValue)
        {
            claims.Add(new Claim("tenant_id", payload.TenantId.Value.ToString()));
        }

        foreach (var role in payload.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in payload.Permissions.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            claims.Add(new Claim("permission", permission));
        }

        foreach (var branchId in payload.BranchIds.Distinct())
        {
            claims.Add(new Claim("branch_id", branchId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: accessExpires,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var rawRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshTokenHash = HashToken(rawRefreshToken);

        return new GeneratedTokenResult(
            accessToken,
            accessExpires,
            rawRefreshToken,
            refreshTokenHash,
            refreshExpires);
    }

    public string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToBase64String(bytes);
    }
}
