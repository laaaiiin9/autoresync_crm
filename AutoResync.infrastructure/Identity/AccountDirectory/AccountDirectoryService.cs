using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Identity.AccountDirectory;

/// <summary>
/// Manages globally unique login identities across Platform and all Tenant accounts.
/// </summary>
public sealed class AccountDirectoryService : IAccountDirectoryService
{
    private readonly PlatformDbContext _platformDbContext;

    public AccountDirectoryService(PlatformDbContext platformDbContext)
    {
        _platformDbContext = platformDbContext;
    }

    public string NormalizeEmail(string email)
    {
        return (email ?? string.Empty).Trim().ToUpperInvariant();
    }

    public async Task<domain.Entities.Platform.AccountDirectory?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeEmail(email);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        return await _platformDbContext.AccountDirectory
            .Include(x => x.Tenant)
            .FirstOrDefaultAsync(x => x.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task EnsureEmailAvailableAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeEmail(email);
        if (string.IsNullOrEmpty(normalized))
        {
            throw new DomainException("Email address is required.");
        }

        var exists = await _platformDbContext.AccountDirectory
            .AnyAsync(x => x.NormalizedEmail == normalized, cancellationToken);

        if (exists)
        {
            throw new ConflictException("This email address is already registered in AutoResync. Please use a different email address.");
        }
    }

    public async Task<domain.Entities.Platform.AccountDirectory> RegisterPlatformAccountAsync(
        string email,
        int platformUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureEmailAvailableAsync(email, cancellationToken);

        var entry = new domain.Entities.Platform.AccountDirectory
        {
            NormalizedEmail = NormalizeEmail(email),
            AccountScope = AccountScope.Platform,
            PlatformUserId = platformUserId,
            IsActive = true
        };

        _platformDbContext.AccountDirectory.Add(entry);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public async Task<domain.Entities.Platform.AccountDirectory> RegisterTenantAccountAsync(
        string email,
        int tenantId,
        int tenantUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureEmailAvailableAsync(email, cancellationToken);

        var entry = new domain.Entities.Platform.AccountDirectory
        {
            NormalizedEmail = NormalizeEmail(email),
            AccountScope = AccountScope.Tenant,
            TenantId = tenantId,
            TenantUserId = tenantUserId,
            IsActive = true
        };

        _platformDbContext.AccountDirectory.Add(entry);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
        return entry;
    }
}
