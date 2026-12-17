using AutoResync.domain.Enums;

namespace AutoResync.domain.Interfaces.Services;

/// <summary>
/// Scoped per-request context populated server-side from validated JWT claims
/// and the trusted TenantDatabaseConnections table.
/// </summary>
public interface ITenantContext
{
    bool IsAuthenticated { get; }
    AccountScope? AccountScope { get; }
    int? UserId { get; }
    string? Email { get; }
    int? TenantId { get; }
    string? TenantConnectionString { get; }
    IReadOnlyList<int> AuthorizedBranchIds { get; }

    void SetContext(
        AccountScope scope,
        int userId,
        string email,
        int? tenantId,
        string? tenantConnectionString,
        IReadOnlyList<int> authorizedBranchIds);
}
