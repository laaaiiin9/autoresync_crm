using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;

namespace AutoResync.infrastructure.Identity.TenantResolution;

public sealed class TenantContext : ITenantContext
{
    public bool IsAuthenticated { get; private set; }
    public AccountScope? AccountScope { get; private set; }
    public int? UserId { get; private set; }
    public string? Email { get; private set; }
    public int? TenantId { get; private set; }
    public string? TenantConnectionString { get; private set; }
    public IReadOnlyList<int> AuthorizedBranchIds { get; private set; } = Array.Empty<int>();

    public void SetContext(
        AccountScope scope,
        int userId,
        string email,
        int? tenantId,
        string? tenantConnectionString,
        IReadOnlyList<int> authorizedBranchIds)
    {
        IsAuthenticated = true;
        AccountScope = scope;
        UserId = userId;
        Email = email;
        TenantId = tenantId;
        TenantConnectionString = tenantConnectionString;
        AuthorizedBranchIds = authorizedBranchIds;
    }
}
