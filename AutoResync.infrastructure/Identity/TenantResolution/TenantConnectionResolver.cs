using System.Security.Cryptography;
using System.Text;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AutoResync.infrastructure.Identity.TenantResolution;

/// <summary>
/// Resolves and decrypts per-tenant SQL Server connection strings server-side.
/// </summary>
public sealed class TenantConnectionResolver : ITenantConnectionResolver
{
    private const string EncryptedPrefix = "ENC:";
    private readonly PlatformDbContext _platformDbContext;
    private readonly byte[] _encryptionKey;

    public TenantConnectionResolver(PlatformDbContext platformDbContext, IConfiguration configuration)
    {
        _platformDbContext = platformDbContext;
        var keyMaterial = configuration["Security:ConnectionStringEncryptionKey"]
            ?? configuration["JwtSettings:SecretKey"]
            ?? "AutoResync_Dev_Only_Change_In_Production_Key!";
        _encryptionKey = SHA256.HashData(Encoding.UTF8.GetBytes(keyMaterial));
    }

    public async Task<string> GetConnectionStringAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var cloudEndpoint = await _platformDbContext.TenantDatabaseEndpoints
            .Include(x => x.Tenant)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId
                    && x.Environment == DatabaseEnvironment.Cloud,
                cancellationToken);

        if (cloudEndpoint is not null)
        {
            if (!cloudEndpoint.IsProvisioned)
                throw new NotFoundException("Tenant cloud database is not provisioned.");
            if (cloudEndpoint.Tenant.Status != TenantStatus.Active)
                throw new ForbiddenException("This company account is not currently active.");
            return UnprotectConnectionString(cloudEndpoint.EncryptedConnectionString);
        }

        var record = await _platformDbContext.TenantDatabaseConnections
            .Include(x => x.Tenant)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (record is null || !record.IsProvisioned)
        {
            throw new NotFoundException("Tenant database connection is not provisioned.");
        }

        if (record.Tenant.Status != TenantStatus.Active)
        {
            throw new ForbiddenException("This company account is not currently active.");
        }

        return UnprotectConnectionString(record.EncryptedConnectionString);
    }

    public string ProtectConnectionString(string plainConnectionString)
    {
        var plaintextBytes = Encoding.UTF8.GetBytes(plainConnectionString);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_encryptionKey, 16);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        var combined = new byte[nonce.Length + tag.Length + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
        Buffer.BlockCopy(ciphertext, 0, combined, nonce.Length + tag.Length, ciphertext.Length);

        return EncryptedPrefix + Convert.ToBase64String(combined);
    }

    public string UnprotectConnectionString(string protectedConnectionString)
    {
        if (!protectedConnectionString.StartsWith(EncryptedPrefix, StringComparison.Ordinal))
        {
            return protectedConnectionString;
        }

        var combined = Convert.FromBase64String(protectedConnectionString[EncryptedPrefix.Length..]);
        var nonce = combined[..12];
        var tag = combined[12..28];
        var ciphertext = combined[28..];
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(_encryptionKey, 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }
}
