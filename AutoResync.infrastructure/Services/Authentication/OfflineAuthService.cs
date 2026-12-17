using System.Text.Json;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Local.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Services.Authentication;

/// <summary>
/// Manages securely provisioned local session caches for offline-first authentication.
/// Never allows arbitrary offline account creation and always enforces cached tenant/branch scope.
/// </summary>
public sealed class OfflineAuthService : IOfflineAuthService
{
    private readonly LocalDbContext _localDbContext;
    private readonly IPasswordHasher _passwordHasher;

    public OfflineAuthService(LocalDbContext localDbContext, IPasswordHasher passwordHasher)
    {
        _localDbContext = localDbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task CacheVerifiedSessionAsync(
        int tenantId,
        int tenantUserId,
        string email,
        string passwordHash,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions,
        IReadOnlyList<int> branchIds,
        TimeSpan validityPeriod,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        var existing = await _localDbContext.OfflineSessionCache
            .FirstOrDefaultAsync(x => x.NormalizedEmail == normalized, cancellationToken);

        var now = DateTime.UtcNow;

        if (existing is null)
        {
            existing = new OfflineSessionCache
            {
                NormalizedEmail = normalized
            };
            _localDbContext.OfflineSessionCache.Add(existing);
        }

        existing.TenantId = tenantId;
        existing.TenantUserId = tenantUserId;
        existing.PasswordHash = passwordHash;
        existing.RolesJson = JsonSerializer.Serialize(roles);
        existing.PermissionsJson = JsonSerializer.Serialize(permissions);
        existing.BranchIdsJson = JsonSerializer.Serialize(branchIds);
        existing.ExpiresAtUtc = now.Add(validityPeriod);
        existing.IsRevoked = false;
        existing.LastVerifiedOnlineAtUtc = now;

        await _localDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OfflineAuthResult> AuthenticateOfflineAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalized = (email ?? string.Empty).Trim().ToUpperInvariant();
        var cached = await _localDbContext.OfflineSessionCache
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.NormalizedEmail == normalized, cancellationToken);

        if (cached is null || cached.IsRevoked)
        {
            return new OfflineAuthResult(false, "No valid offline session is provisioned for this account.", null, null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<int>());
        }

        if (cached.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return new OfflineAuthResult(false, "Offline session has expired. Please sign in while online to refresh access.", null, null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<int>());
        }

        if (!_passwordHasher.VerifyPassword(password, cached.PasswordHash))
        {
            return new OfflineAuthResult(false, "Invalid email or password.", null, null, null, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<int>());
        }

        var roles = JsonSerializer.Deserialize<List<string>>(cached.RolesJson) ?? new List<string>();
        var permissions = JsonSerializer.Deserialize<List<string>>(cached.PermissionsJson) ?? new List<string>();
        var branchIds = JsonSerializer.Deserialize<List<int>>(cached.BranchIdsJson) ?? new List<int>();

        return new OfflineAuthResult(
            true,
            null,
            cached.TenantId,
            cached.TenantUserId,
            (email ?? string.Empty).Trim(),
            roles,
            permissions,
            branchIds);
    }

    public async Task RevokeCachedSessionAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = (email ?? string.Empty).Trim().ToUpperInvariant();
        var cached = await _localDbContext.OfflineSessionCache
            .FirstOrDefaultAsync(x => x.NormalizedEmail == normalized, cancellationToken);

        if (cached is not null)
        {
            cached.IsRevoked = true;
            await _localDbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
