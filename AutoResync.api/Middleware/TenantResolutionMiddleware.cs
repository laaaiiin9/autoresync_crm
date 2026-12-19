using System.Security.Claims;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;

namespace AutoResync.api.Middleware;

/// <summary>
/// Resolves authenticated user scope, tenant identity, branch access, and per-tenant
/// database connection string strictly from validated server-issued JWT claims.
/// Desktop clients can never supply or override a tenant database.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantContext tenantContext,
        ITenantConnectionResolver connectionResolver)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var scopeClaim = context.User.FindFirstValue("account_scope");
            var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var emailClaim = context.User.FindFirstValue(ClaimTypes.Email)
                ?? context.User.FindFirstValue("email")
                ?? string.Empty;

            if (Enum.TryParse<AccountScope>(scopeClaim, true, out var scope)
                && int.TryParse(userIdClaim, out var userId))
            {
                int? tenantId = null;
                string? connectionString = null;

                if (scope == AccountScope.Tenant)
                {
                    var tenantIdClaim = context.User.FindFirstValue("tenant_id");
                    if (int.TryParse(tenantIdClaim, out var parsedTenantId))
                    {
                        tenantId = parsedTenantId;
                        connectionString = await connectionResolver.GetConnectionStringAsync(
                            parsedTenantId,
                            context.RequestAborted);
                    }
                }

                var isOwner = context.User.IsInRole(AutoResync.domain.Common.SystemRoles.Owner);
                var branchIds = isOwner
                    ? new List<int>()
                    : context.User.FindAll("branch_id")
                        .Select(c => int.TryParse(c.Value, out var b) ? b : (int?)null)
                        .Where(b => b.HasValue)
                        .Select(b => b!.Value)
                        .Distinct()
                        .ToList();

                tenantContext.SetContext(scope, userId, emailClaim, tenantId, connectionString, branchIds);
            }
        }

        await _next(context);
    }
}
