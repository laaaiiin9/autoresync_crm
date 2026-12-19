using AutoResync.api.DTOs.Auth;
using AutoResync.api.Interfaces.Auth;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Auth;

/// <summary>
/// Implements unified login (no tenant code) using the central trusted AccountDirectory,
/// isolating PlatformUsers from per-tenant Users databases.
/// </summary>
public sealed class AuthService : IAuthService
{
    private const string GenericLoginError = "Invalid email or password.";
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly PlatformDbContext _platformDbContext;
    private readonly IAccountDirectoryService _accountDirectoryService;
    private readonly ITenantConnectionResolver _tenantConnectionResolver;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(
        PlatformDbContext platformDbContext,
        IAccountDirectoryService accountDirectoryService,
        ITenantConnectionResolver tenantConnectionResolver,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _platformDbContext = platformDbContext;
        _accountDirectoryService = accountDirectoryService;
        _tenantConnectionResolver = tenantConnectionResolver;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var directoryEntry = await _accountDirectoryService.FindByEmailAsync(request.Email, cancellationToken);
        if (directoryEntry is null || !directoryEntry.IsActive)
        {
            await LogPlatformLoginAttemptAsync(null, request.Email, false, "Account not found or inactive.", ipAddress, cancellationToken);
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        return directoryEntry.AccountScope switch
        {
            AccountScope.Platform => await AuthenticatePlatformUserAsync(directoryEntry, request, ipAddress, cancellationToken),
            AccountScope.Tenant => await AuthenticateTenantUserAsync(directoryEntry, request, ipAddress, cancellationToken),
            _ => throw new UnauthorizedAccessException(GenericLoginError)
        };
    }

    private async Task<AuthResponseDto> AuthenticatePlatformUserAsync(
        AccountDirectory directoryEntry,
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        if (!directoryEntry.PlatformUserId.HasValue)
        {
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        var user = await _platformDbContext.PlatformUsers
            .FirstOrDefaultAsync(x => x.Id == directoryEntry.PlatformUserId.Value, cancellationToken);

        if (user is null || user.Status != AccountStatus.Active)
        {
            await LogPlatformLoginAttemptAsync(user?.Id, request.Email, false, "Platform user inactive or missing.", ipAddress, cancellationToken);
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        if (user.LockoutEndsAt.HasValue && user.LockoutEndsAt.Value > DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Account is temporarily locked due to multiple failed attempts. Please try again later.");
        }

        var runtimeSettings = await GetRuntimeSettingsAsync(cancellationToken);

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= runtimeSettings.MaxFailedAttempts)
            {
                user.LockoutEndsAt = DateTime.UtcNow.Add(runtimeSettings.LockoutDuration);
            }

            await _platformDbContext.SaveChangesAsync(cancellationToken);
            await LogPlatformLoginAttemptAsync(user.Id, user.Email, false, "Invalid password.", ipAddress, cancellationToken);
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndsAt = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        var roles = new[] { user.RoleName };
        var permissions = Permissions.SuperAdminPermissions;
        var fullName = $"{user.FirstName} {user.LastName}".Trim();

        var tokens = _tokenService.GenerateTokens(new TokenPayload(
            UserId: user.Id,
            Email: user.Email,
            FullName: fullName,
            AccountScope: AccountScope.Platform,
            TenantId: null,
            Roles: roles,
            Permissions: permissions,
            BranchIds: Array.Empty<int>()));

        await LogPlatformLoginAttemptAsync(user.Id, user.Email, true, "Platform login succeeded.", ipAddress, cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc,
            AccountScope = AccountScope.Platform.ToString(),
            UserId = user.Id,
            FullName = fullName,
            Email = user.Email,
            Roles = roles,
            Permissions = permissions,
            AuthorizedBranchIds = Array.Empty<int>(),
            AuthorizedNavigationModules = BuildNavigationModules(AccountScope.Platform, permissions)
        };
    }

    private async Task<AuthResponseDto> AuthenticateTenantUserAsync(
        AccountDirectory directoryEntry,
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        if (!directoryEntry.TenantId.HasValue || !directoryEntry.TenantUserId.HasValue || directoryEntry.Tenant is null)
        {
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        var runtimeSettings = await GetRuntimeSettingsAsync(cancellationToken);

        if (directoryEntry.Tenant.Status != TenantStatus.Active)
        {
            throw new UnauthorizedAccessException($"Your company account is currently suspended or not active. Contact {runtimeSettings.SupportEmail}.");
        }

        // Enforce Subscription Status & EndDate (with optional grace period)
        var latestSub = await _platformDbContext.Subscriptions
            .Where(s => s.TenantId == directoryEntry.TenantId.Value)
            .OrderByDescending(s => s.Status == SubscriptionStatus.Active)
            .ThenByDescending(s => s.EndDate)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestSub is null || latestSub.Status == SubscriptionStatus.Cancelled)
        {
            throw new UnauthorizedAccessException($"Your company does not have an active subscription. Contact {runtimeSettings.SupportEmail}.");
        }

        if (latestSub.Status == SubscriptionStatus.Suspended)
        {
            throw new UnauthorizedAccessException($"Your company subscription is currently suspended. Please settle payment or contact {runtimeSettings.SupportEmail}.");
        }

        if (latestSub.Status == SubscriptionStatus.Expired)
        {
            throw new UnauthorizedAccessException($"Your company subscription expired on {latestSub.EndDate:MM-dd-yyyy}. Please renew to continue ({runtimeSettings.SupportEmail}).");
        }

        var effectiveCutoff = latestSub.EndDate.AddDays(runtimeSettings.GracePeriodDays);
        if (effectiveCutoff < DateTime.UtcNow)
        {
            var prevStatus = latestSub.Status;
            latestSub.Status = SubscriptionStatus.Expired;
            _platformDbContext.SubscriptionHistory.Add(new SubscriptionHistory
            {
                SubscriptionId = latestSub.Id,
                PreviousStatus = prevStatus,
                NewStatus = SubscriptionStatus.Expired,
                Action = "AutoExpiredOnLogin",
                Remarks = $"Subscription expired on {latestSub.EndDate:MM-dd-yyyy}."
            });
            await _platformDbContext.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException($"Your company subscription expired on {latestSub.EndDate:MM-dd-yyyy}. Please renew to continue ({runtimeSettings.SupportEmail}).");
        }

        var connectionString = await _tenantConnectionResolver.GetConnectionStringAsync(
            directoryEntry.TenantId.Value,
            cancellationToken);

        await using var tenantDb = CreateTenantDbContext(connectionString);

        var user = await tenantDb.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == directoryEntry.TenantUserId.Value, cancellationToken);

        if (user is null || user.Status != AccountStatus.Active)
        {
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        if (user.LockoutEndsAt.HasValue && user.LockoutEndsAt.Value > DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Account is temporarily locked due to multiple failed attempts. Please try again later.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= runtimeSettings.MaxFailedAttempts)
            {
                user.LockoutEndsAt = DateTime.UtcNow.Add(runtimeSettings.LockoutDuration);
            }

            await tenantDb.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException(GenericLoginError);
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndsAt = null;
        user.LastLoginAt = DateTime.UtcNow;

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var (planCode, planName) = await ApplySubscriptionPlanRestrictionsAsync(directoryEntry.TenantId.Value, permissions, cancellationToken);
        var isOwner = roles.Any(r => string.Equals(r, SystemRoles.Owner, StringComparison.OrdinalIgnoreCase));
        var branchIds = isOwner
            ? new List<int>()
            : user.UserBranches.Select(ub => ub.BranchId).Distinct().ToList();
        var fullName = $"{user.FirstName} {user.LastName}".Trim();

        var tokens = _tokenService.GenerateTokens(new TokenPayload(
            UserId: user.Id,
            Email: user.Email,
            FullName: fullName,
            AccountScope: AccountScope.Tenant,
            TenantId: directoryEntry.TenantId.Value,
            Roles: roles,
            Permissions: permissions,
            BranchIds: branchIds));

        tenantDb.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.RefreshTokenHash,
            ExpiresAt = tokens.RefreshTokenExpiresAtUtc,
            DeviceName = request.DeviceName
        });

        await tenantDb.SaveChangesAsync(cancellationToken);
        await LogPlatformLoginAttemptAsync(null, user.Email, true, $"Tenant {directoryEntry.TenantId.Value} login succeeded.", ipAddress, cancellationToken);

        // Check if there is an active published Terms & Conditions version that this tenant has not yet accepted
        PendingTermsDto? pendingTerms = null;
        var activeTerms = await _platformDbContext.TermsVersions.AsNoTracking()
            .Where(t => t.IsPublished && !t.IsArchived)
            .OrderByDescending(t => t.PublishedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeTerms != null)
        {
            var accepted = await _platformDbContext.TermsAcceptances.AsNoTracking()
                .AnyAsync(a => a.TenantId == directoryEntry.TenantId.Value && a.TermsVersionId == activeTerms.Id, cancellationToken);
            if (!accepted)
            {
                pendingTerms = new PendingTermsDto
                {
                    TermsVersionId = activeTerms.Id,
                    VersionNumber = activeTerms.VersionNumber,
                    Title = activeTerms.Title,
                    Content = activeTerms.Content
                };
            }
        }

        return new AuthResponseDto
        {
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc,
            AccountScope = AccountScope.Tenant.ToString(),
            UserId = user.Id,
            FullName = fullName,
            Email = user.Email,
            TenantId = directoryEntry.TenantId.Value,
            CompanyName = directoryEntry.Tenant.CompanyName,
            PlanCode = planCode,
            PlanName = planName,
            Roles = roles,
            Permissions = permissions,
            AuthorizedBranchIds = branchIds,
            AuthorizedNavigationModules = BuildNavigationModules(AccountScope.Tenant, permissions, roles),
            RequiresTermsAcceptance = pendingTerms != null,
            PendingTerms = pendingTerms
        };
    }

    public async Task AcceptTermsAsync(
        int tenantId,
        int termsVersionId,
        int? userId,
        string? email,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var terms = await _platformDbContext.TermsVersions
            .FirstOrDefaultAsync(t => t.Id == termsVersionId && t.IsPublished, cancellationToken)
            ?? throw new NotFoundException(nameof(TermsVersion), termsVersionId);

        var exists = await _platformDbContext.TermsAcceptances
            .AnyAsync(a => a.TenantId == tenantId && a.TermsVersionId == termsVersionId, cancellationToken);
        if (!exists)
        {
            _platformDbContext.TermsAcceptances.Add(new TermsAcceptance
            {
                TenantId = tenantId,
                TermsVersionId = termsVersionId,
                AcceptedByEmail = email ?? "tenant@autoresync.local",
                AcceptedAt = DateTime.UtcNow,
                IpAddress = ipAddress,
                CreatedBy = userId
            });

            _platformDbContext.PlatformAuditLogs.Add(new PlatformAuditLog
            {
                ActorUserId = null,
                ActorEmail = email,
                Action = "Terms.Accepted",
                EntityName = nameof(TermsVersion),
                EntityId = terms.VersionNumber,
                Details = $"Tenant #{tenantId} ({email}) accepted Terms & Conditions {terms.VersionNumber}.",
                OccurredAt = DateTime.UtcNow
            });

            await _platformDbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<(int MaxFailedAttempts, TimeSpan LockoutDuration, int GracePeriodDays, string SupportEmail)> GetRuntimeSettingsAsync(
        CancellationToken ct)
    {
        var map = await _platformDbContext.PlatformSettings.AsNoTracking()
            .ToDictionaryAsync(s => s.SettingKey, s => s.SettingValue, StringComparer.OrdinalIgnoreCase, ct);

        int maxAttempts = map.TryGetValue("MaxFailedLoginAttempts", out var ma) && int.TryParse(ma, out var parsedMa) && parsedMa > 0
            ? parsedMa : MaxFailedAttempts;
        int lockoutMins = map.TryGetValue("LockoutDurationMinutes", out var lm) && int.TryParse(lm, out var parsedLm) && parsedLm > 0
            ? parsedLm : (int)LockoutDuration.TotalMinutes;
        int graceDays = map.TryGetValue("SubscriptionGracePeriodDays", out var gd) && int.TryParse(gd, out var parsedGd) && parsedGd >= 0
            ? parsedGd : 0;
        string supportEmail = map.TryGetValue("SupportEmail", out var se) && !string.IsNullOrWhiteSpace(se)
            ? se.Trim() : "support@autoresync.local";

        return (maxAttempts, TimeSpan.FromMinutes(lockoutMins), graceDays, supportEmail);
    }

    public async Task<AuthResponseDto> RefreshTenantTokenAsync(
        int tenantId,
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var connectionString = await _tenantConnectionResolver.GetConnectionStringAsync(tenantId, cancellationToken);
        await using var tenantDb = CreateTenantDbContext(connectionString);

        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var existingToken = await tenantDb.RefreshTokens
            .Include(rt => rt.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
            .Include(rt => rt.User)
                .ThenInclude(u => u.UserBranches)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null || existingToken.RevokedAt.HasValue || existingToken.ExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Refresh token is invalid or expired.");
        }

        var user = existingToken.User;
        if (user.Status != AccountStatus.Active)
        {
            throw new UnauthorizedAccessException("User account is not active.");
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var isOwnerRefresh = roles.Any(r => string.Equals(r, SystemRoles.Owner, StringComparison.OrdinalIgnoreCase));
        var branchIds = isOwnerRefresh
            ? new List<int>()
            : user.UserBranches.Select(ub => ub.BranchId).Distinct().ToList();
        var fullName = $"{user.FirstName} {user.LastName}".Trim();

        var (refreshPlanCode, refreshPlanName) = await ApplySubscriptionPlanRestrictionsAsync(tenantId, permissions, cancellationToken);

        var newTokens = _tokenService.GenerateTokens(new TokenPayload(
            UserId: user.Id,
            Email: user.Email,
            FullName: fullName,
            AccountScope: AccountScope.Tenant,
            TenantId: tenantId,
            Roles: roles,
            Permissions: permissions,
            BranchIds: branchIds));

        // Rotate refresh token
        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.ReplacedByTokenHash = newTokens.RefreshTokenHash;

        tenantDb.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newTokens.RefreshTokenHash,
            ExpiresAt = newTokens.RefreshTokenExpiresAtUtc,
            DeviceName = request.DeviceName ?? existingToken.DeviceName
        });

        await tenantDb.SaveChangesAsync(cancellationToken);

        var companyName = await _platformDbContext.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.CompanyName)
            .FirstOrDefaultAsync(cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = newTokens.AccessToken,
            AccessTokenExpiresAtUtc = newTokens.AccessTokenExpiresAtUtc,
            RefreshToken = newTokens.RefreshToken,
            RefreshTokenExpiresAtUtc = newTokens.RefreshTokenExpiresAtUtc,
            AccountScope = AccountScope.Tenant.ToString(),
            UserId = user.Id,
            FullName = fullName,
            Email = user.Email,
            TenantId = tenantId,
            CompanyName = companyName,
            PlanCode = refreshPlanCode,
            PlanName = refreshPlanName,
            Roles = roles,
            Permissions = permissions,
            AuthorizedBranchIds = branchIds,
            AuthorizedNavigationModules = BuildNavigationModules(AccountScope.Tenant, permissions, roles)
        };
    }

    public async Task LogoutTenantAsync(
        int tenantId,
        int userId,
        string? refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var connectionString = await _tenantConnectionResolver.GetConnectionStringAsync(tenantId, cancellationToken);
        await using var tenantDb = CreateTenantDbContext(connectionString);

        var tokenHash = _tokenService.HashToken(refreshToken);
        var existingToken = await tenantDb.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == userId, cancellationToken);

        if (existingToken is not null && !existingToken.RevokedAt.HasValue)
        {
            existingToken.RevokedAt = DateTime.UtcNow;
            await tenantDb.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<(string PlanCode, string PlanName)> ApplySubscriptionPlanRestrictionsAsync(int tenantId, List<string> permissions, CancellationToken ct)
    {
        var latestSub = await _platformDbContext.Subscriptions
            .Include(s => s.SubscriptionPlan)
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && !s.IsDeleted)
            .OrderByDescending(s => s.EndDate)
            .ThenByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct);

        var planCode = latestSub?.SubscriptionPlan?.Code?.Trim().ToUpperInvariant() ?? "STARTER";
        var planName = latestSub?.SubscriptionPlan?.Name?.Trim() ?? "Starter";
        var isStarter = planCode == "STARTER" || planName.Contains("Starter", StringComparison.OrdinalIgnoreCase);

        // Starter plan: 1 branch, 3 users, Basic Reports only, Simple Analytics, and No Loyalty/Retention Management
        if (isStarter)
        {
            permissions.RemoveAll(p => string.Equals(p, Permissions.LoyaltyManage, StringComparison.OrdinalIgnoreCase));
        }

        return (planCode, planName);
    }

    private static TenantDbContext CreateTenantDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"))
            .Options;

        return new TenantDbContext(options);
    }

    private async Task LogPlatformLoginAttemptAsync(
        int? actorUserId,
        string email,
        bool succeeded,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        _platformDbContext.PlatformAuditLogs.Add(new PlatformAuditLog
        {
            ActorUserId = actorUserId,
            ActorEmail = email,
            Action = succeeded ? "Auth.LoginSucceeded" : "Auth.LoginFailed",
            EntityName = "Authentication",
            Details = details,
            IpAddress = ipAddress,
            OccurredAt = DateTime.UtcNow
        });

        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyList<string> BuildNavigationModules(AccountScope scope, IReadOnlyList<string> permissions, IReadOnlyList<string>? roles = null)
    {
        var modules = new List<string>();
        var permSet = new HashSet<string>(permissions, StringComparer.OrdinalIgnoreCase);
        var roleSet = new HashSet<string>(roles ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

        if (scope == AccountScope.Platform)
        {
            modules.Add("PlatformOverview");
            if (permSet.Contains(Permissions.TenantsManage)) modules.Add("Companies");
            if (permSet.Contains(Permissions.PlatformUsersManage)) modules.Add("PlatformUsers");
            if (permSet.Contains(Permissions.SubscriptionsManage))
            {
                modules.Add("SubscriptionPlans");
                modules.Add("Subscriptions");
            }
            if (permSet.Contains(Permissions.TermsManage)) modules.Add("TermsAndConditions");
            if (permSet.Contains(Permissions.PlatformSettingsManage)) modules.Add("PlatformSettings");
            if (permSet.Contains(Permissions.PlatformAuditLogsView)) modules.Add("AuditLogs");
            return modules;
        }

        modules.Add("Overview");
        if (permSet.Contains(Permissions.BranchesManage)) modules.Add("Branches");
        if (permSet.Contains(Permissions.UsersManage)) modules.Add("Employees");
        if (permSet.Contains(Permissions.CustomersView)) modules.Add("Customers");
        if (permSet.Contains(Permissions.VehiclesView)) modules.Add("Vehicles");
        if (permSet.Contains(Permissions.InquiriesView)) modules.Add("Inquiries");
        if (permSet.Contains(Permissions.RepairJobsView)) modules.Add("RepairJobs");
        if (permSet.Contains(Permissions.EquipmentView) || permSet.Contains(Permissions.EquipmentRequest)) modules.Add("Equipment");
        if (permSet.Contains(Permissions.PaymentsView)) modules.Add("Payments");
        if (permSet.Contains(Permissions.FeedbackManage))
        {
            modules.Add("Feedback");
            modules.Add("Complaints");
        }
        if (permSet.Contains(Permissions.LoyaltyManage)) modules.Add("Loyalty");
        if (permSet.Contains(Permissions.NotificationsView)) modules.Add("Notifications");
        if (permSet.Contains(Permissions.ReportsView)) modules.Add("Reports");
        if (roleSet.Contains(SystemRoles.Owner) || roleSet.Contains(SystemRoles.Manager))
            modules.Add("TenantAuditLogs");
        if (roleSet.Contains(SystemRoles.Owner))
            modules.Add("MySubscription");
        return modules;
    }
}
