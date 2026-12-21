using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Platform;

public interface ITenantManagementService
{
    Task<PagedResult<TenantListItemDto>> GetTenantsAsync(TenantQueryDto query, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> GetTenantByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TenantProvisioningResponseDto> RegisterAndProvisionAsync(RegisterTenantRequestDto request, int? actorUserId, CancellationToken cancellationToken = default);
    Task<TenantProvisioningResponseDto> RetryProvisioningAsync(int id, RetryProvisioningRequestDto request, int? actorUserId, CancellationToken cancellationToken = default);
    Task<TenantDetailDto> UpdateTenantAsync(int id, UpdateTenantRequestDto request, int? actorUserId, CancellationToken cancellationToken = default);
    Task ActivateTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default);
    Task SuspendTenantAsync(int id, string reason, int? actorUserId, CancellationToken cancellationToken = default);
    Task SoftDeleteTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default);
    Task RestoreTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantProvisioningLogDto>> GetProvisioningLogsAsync(int id, CancellationToken cancellationToken = default);
    Task<OwnerAccountInfoDto> GetOwnerAccountAsync(int tenantId, CancellationToken cancellationToken = default);
    Task<OwnerAccountInfoDto> RecoverOwnerAccountAsync(int tenantId, RecoverOwnerAccountRequestDto request, int? actorUserId, CancellationToken cancellationToken = default);
    Task<TenantMigrationExecutionResponseDto> ApplyMigrationsAsync(int tenantId, int? actorUserId, CancellationToken cancellationToken = default);
    Task<TenantCloudDatabaseConfigDto> GetCloudDatabaseConfigAsync(
        int tenantId,
        CancellationToken cancellationToken = default);
    Task<TenantMigrationExecutionResponseDto> ConfigureCloudDatabaseAsync(
        int tenantId,
        ConfigureTenantCloudDatabaseRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default);
}
