using AutoResync.domain.Entities.Platform;

namespace AutoResync.domain.Interfaces.Services;

public interface IAccountDirectoryService
{
    string NormalizeEmail(string email);
    Task<AccountDirectory?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task EnsureEmailAvailableAsync(string email, CancellationToken cancellationToken = default);
    Task<AccountDirectory> RegisterPlatformAccountAsync(string email, int platformUserId, CancellationToken cancellationToken = default);
    Task<AccountDirectory> RegisterTenantAccountAsync(string email, int tenantId, int tenantUserId, CancellationToken cancellationToken = default);
}
