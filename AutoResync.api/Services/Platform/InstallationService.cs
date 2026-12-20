using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Exceptions;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Platform;

public sealed class InstallationService : IInstallationService
{
    private readonly PlatformDbContext _db;

    public InstallationService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<InstallationDto> RegisterAsync(
        int tenantId,
        RegisterInstallationRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var tenantExists = await _db.Tenants
            .AsNoTracking()
            .AnyAsync(x => x.Id == tenantId && !x.IsDeleted, cancellationToken);
        if (!tenantExists)
        {
            throw new NotFoundException("Tenant", tenantId);
        }

        var installationId = request.InstallationId.Trim();
        var installation = await _db.TenantInstallations
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId && x.InstallationId == installationId,
                cancellationToken);

        if (installation is null)
        {
            installation = new TenantInstallation
            {
                TenantId = tenantId,
                InstallationId = installationId,
                CreatedBy = actorUserId
            };
            _db.TenantInstallations.Add(installation);
        }

        installation.DeviceName = request.DeviceName.Trim();
        installation.AgentVersion = request.AgentVersion.Trim();
        installation.IsActive = true;
        installation.RevokedAtUtc = null;
        installation.LastSeenAtUtc = DateTime.UtcNow;
        installation.UpdatedBy = actorUserId;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(installation);
    }

    public async Task<IReadOnlyList<InstallationDto>> ListAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TenantInstallations
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.InstallationId)
            .Select(x => new InstallationDto
            {
                Id = x.Id,
                TenantId = x.TenantId,
                InstallationId = x.InstallationId,
                DeviceName = x.DeviceName,
                AgentVersion = x.AgentVersion,
                IsActive = x.IsActive,
                RegisteredAtUtc = x.RegisteredAtUtc,
                LastSeenAtUtc = x.LastSeenAtUtc,
                LastSyncAtUtc = x.LastSyncAtUtc,
                LocalSchemaVersion = x.LocalSchemaVersion,
                RevokedAtUtc = x.RevokedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task RevokeAsync(
        int tenantId,
        string installationId,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var installation = await _db.TenantInstallations
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId && x.InstallationId == installationId,
                cancellationToken)
            ?? throw new NotFoundException("Installation", installationId);

        installation.IsActive = false;
        installation.RevokedAtUtc = DateTime.UtcNow;
        installation.UpdatedBy = actorUserId;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<InstallationDto> HeartbeatAsync(
        int tenantId,
        InstallationHeartbeatRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var installation = await _db.TenantInstallations
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId
                    && x.InstallationId == request.InstallationId.Trim(),
                cancellationToken)
            ?? throw new NotFoundException("Installation", request.InstallationId);

        if (!installation.IsActive || installation.RevokedAtUtc.HasValue)
        {
            throw new ForbiddenException("This installation has been revoked.");
        }

        installation.AgentVersion = request.AgentVersion.Trim();
        installation.LocalSchemaVersion = string.IsNullOrWhiteSpace(request.LocalSchemaVersion)
            ? installation.LocalSchemaVersion
            : request.LocalSchemaVersion.Trim();
        installation.LastSeenAtUtc = DateTime.UtcNow;
        if (request.LastSyncAtUtc.HasValue)
        {
            installation.LastSyncAtUtc = request.LastSyncAtUtc.Value;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Map(installation);
    }

    private static InstallationDto Map(TenantInstallation x) => new()
    {
        Id = x.Id,
        TenantId = x.TenantId,
        InstallationId = x.InstallationId,
        DeviceName = x.DeviceName,
        AgentVersion = x.AgentVersion,
        IsActive = x.IsActive,
        RegisteredAtUtc = x.RegisteredAtUtc,
        LastSeenAtUtc = x.LastSeenAtUtc,
        LastSyncAtUtc = x.LastSyncAtUtc,
        LocalSchemaVersion = x.LocalSchemaVersion,
        RevokedAtUtc = x.RevokedAtUtc
    };
}
