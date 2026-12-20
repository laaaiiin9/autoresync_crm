using AutoResync.api.DTOs.Platform.Tenants;

namespace AutoResync.api.Interfaces.Platform;

public interface IInstallationService
{
    Task<InstallationDto> RegisterAsync(
        int tenantId,
        RegisterInstallationRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InstallationDto>> ListAsync(
        int tenantId,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        int tenantId,
        string installationId,
        int? actorUserId,
        CancellationToken cancellationToken = default);

    Task<InstallationDto> HeartbeatAsync(
        int tenantId,
        InstallationHeartbeatRequestDto request,
        CancellationToken cancellationToken = default);
}
