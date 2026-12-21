using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.api.Helpers;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace AutoResync.api.Services.Platform;

public sealed class TenantManagementService : ITenantManagementService
{
    private readonly PlatformDbContext _platformDbContext;
    private readonly ITenantProvisioningService _provisioningService;
    private readonly ITenantConnectionResolver _connectionResolver;
    private readonly IAccountDirectoryService _accountDirectoryService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantMigrationService _tenantMigrationService;

    public TenantManagementService(
        PlatformDbContext platformDbContext,
        ITenantProvisioningService provisioningService,
        ITenantConnectionResolver connectionResolver,
        IAccountDirectoryService accountDirectoryService,
        IPasswordHasher passwordHasher,
        ITenantMigrationService tenantMigrationService)
    {
        _platformDbContext = platformDbContext;
        _provisioningService = provisioningService;
        _connectionResolver = connectionResolver;
        _accountDirectoryService = accountDirectoryService;
        _passwordHasher = passwordHasher;
        _tenantMigrationService = tenantMigrationService;
    }

    public async Task<PagedResult<TenantListItemDto>> GetTenantsAsync(
        TenantQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var tenantsQuery = query.IncludeArchived
            ? _platformDbContext.Tenants.IgnoreQueryFilters()
            : _platformDbContext.Tenants.AsQueryable();

        tenantsQuery = tenantsQuery
            .Include(t => t.DatabaseConnection)
            .Include(t => t.Subscriptions)
                .ThenInclude(s => s.SubscriptionPlan)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            tenantsQuery = tenantsQuery.Where(t =>
                t.CompanyName.ToLower().Contains(term) ||
                t.CompanyCode.ToLower().Contains(term) ||
                t.BusinessEmail.ToLower().Contains(term));
        }

        if (query.Status.HasValue)
        {
            tenantsQuery = tenantsQuery.Where(t => t.Status == query.Status.Value);
        }

        var totalCount = await tenantsQuery.CountAsync(cancellationToken);

        var items = await tenantsQuery
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TenantListItemDto
            {
                Id = t.Id,
                CompanyName = t.CompanyName,
                CompanyCode = t.CompanyCode,
                BusinessEmail = t.BusinessEmail,
                ContactNumber = t.ContactNumber,
                Status = t.Status.ToString(),
                IsDatabaseProvisioned = t.DatabaseConnection != null && t.DatabaseConnection.IsProvisioned,
                CurrentSchemaVersion = t.DatabaseConnection != null ? t.DatabaseConnection.CurrentSchemaVersion : null,
                CurrentPlanName = t.Subscriptions
                    .OrderByDescending(s => s.CreatedAt)
                    .Select(s => s.SubscriptionPlan.Name)
                    .FirstOrDefault(),
                IsDeleted = t.IsDeleted,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<TenantListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<TenantDetailDto> GetTenantByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .IgnoreQueryFilters()
            .Include(t => t.DatabaseConnection)
            .Include(t => t.ProvisioningLogs)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        return MapToDetailDto(tenant);
    }

    public async Task<TenantProvisioningResponseDto> RegisterAndProvisionAsync(
        RegisterTenantRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var generatedCode = string.IsNullOrWhiteSpace(request.CompanyCode)
            ? $"COMP-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}"
            : request.CompanyCode.Trim().ToUpperInvariant();

        var result = await _provisioningService.RegisterAndProvisionTenantAsync(
            new TenantRegistrationModel(
                CompanyName: request.CompanyName,
                CompanyCode: generatedCode,
                BusinessEmail: request.BusinessEmail,
                ContactNumber: PhoneNormalizer.NormalizeE164(request.ContactNumber),
                Address: request.Address,
                SubscriptionPlanId: request.SubscriptionPlanId,
                BillingPeriod: request.BillingPeriod,
                InitialOwnerFirstName: request.InitialOwnerFirstName,
                InitialOwnerLastName: request.InitialOwnerLastName,
                InitialOwnerEmail: request.InitialOwnerEmail,
                InitialOwnerPassword: request.InitialOwnerPassword,
                ActorUserId: actorUserId),
            cancellationToken);

        return new TenantProvisioningResponseDto
        {
            TenantId = result.TenantId,
            CompanyName = result.CompanyName,
            CompanyCode = result.CompanyCode,
            Status = result.Status.ToString(),
            IsProvisioned = result.IsProvisioned,
            InitialOwnerEmail = result.InitialOwnerEmail,
            AppliedMigrationsCount = result.AppliedMigrations.Count
        };
    }

    public async Task<TenantProvisioningResponseDto> RetryProvisioningAsync(
        int id,
        RetryProvisioningRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var result = await _provisioningService.RetryProvisioningAsync(
            id,
            request.InitialOwnerFirstName,
            request.InitialOwnerLastName,
            request.InitialOwnerEmail,
            request.InitialOwnerPassword,
            actorUserId,
            cancellationToken);

        return new TenantProvisioningResponseDto
        {
            TenantId = result.TenantId,
            CompanyName = result.CompanyName,
            CompanyCode = result.CompanyCode,
            Status = result.Status.ToString(),
            IsProvisioned = result.IsProvisioned,
            InitialOwnerEmail = result.InitialOwnerEmail,
            AppliedMigrationsCount = result.AppliedMigrations.Count
        };
    }

    public async Task<TenantDetailDto> UpdateTenantAsync(
        int id,
        UpdateTenantRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .Include(t => t.DatabaseConnection)
            .Include(t => t.ProvisioningLogs)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        var normalizedEmail = request.BusinessEmail.Trim().ToLowerInvariant();
        var duplicateEmail = await _platformDbContext.Tenants.IgnoreQueryFilters()
            .AnyAsync(t => t.Id != id && t.BusinessEmail.ToLower() == normalizedEmail, cancellationToken);

        if (duplicateEmail)
        {
            throw new ConflictException($"Business email '{request.BusinessEmail}' is already used by another company.");
        }

        tenant.CompanyName = request.CompanyName.Trim();
        tenant.BusinessEmail = request.BusinessEmail.Trim();
        tenant.ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber);
        tenant.Address = request.Address.Trim();
        tenant.UpdatedBy = actorUserId;

        await AddAuditAsync(actorUserId, "Tenant.Updated", id, $"Updated tenant '{tenant.CompanyName}'.", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        return MapToDetailDto(tenant);
    }

    public async Task ActivateTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .Include(t => t.DatabaseConnection)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        if (tenant.DatabaseConnection is null || !tenant.DatabaseConnection.IsProvisioned)
        {
            throw new DomainException("Tenant cannot be activated before its database is provisioned.");
        }

        tenant.Status = TenantStatus.Active;
        tenant.ActivatedAt ??= DateTime.UtcNow;
        tenant.SuspendedAt = null;
        tenant.SuspensionReason = null;
        tenant.UpdatedBy = actorUserId;

        await AddAuditAsync(actorUserId, "Tenant.Activated", id, $"Activated tenant '{tenant.CompanyName}'.", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SuspendTenantAsync(int id, string reason, int? actorUserId, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        tenant.Status = TenantStatus.Suspended;
        tenant.SuspendedAt = DateTime.UtcNow;
        tenant.SuspensionReason = reason.Trim();
        tenant.UpdatedBy = actorUserId;

        await AddAuditAsync(actorUserId, "Tenant.Suspended", id, $"Suspended tenant '{tenant.CompanyName}': {reason}", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        tenant.IsDeleted = true;
        tenant.DeletedAt = DateTime.UtcNow;
        tenant.DeletedBy = actorUserId;
        tenant.Status = TenantStatus.Deactivated;

        await AddAuditAsync(actorUserId, "Tenant.SoftDeleted", id, $"Archived/deactivated tenant '{tenant.CompanyName}'.", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RestoreTenantAsync(int id, int? actorUserId, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .IgnoreQueryFilters()
            .Include(t => t.DatabaseConnection)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tenant", id);

        if (!tenant.IsDeleted)
        {
            throw new DomainException("Tenant is not archived.");
        }

        tenant.IsDeleted = false;
        tenant.DeletedAt = null;
        tenant.DeletedBy = null;
        tenant.Status = tenant.DatabaseConnection?.IsProvisioned == true
            ? TenantStatus.Active
            : TenantStatus.PendingProvisioning;
        tenant.UpdatedBy = actorUserId;

        await AddAuditAsync(actorUserId, "Tenant.Restored", id, $"Restored tenant '{tenant.CompanyName}'.", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TenantProvisioningLogDto>> GetProvisioningLogsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _platformDbContext.TenantProvisioningLogs
            .AsNoTracking()
            .Where(l => l.TenantId == id)
            .OrderByDescending(l => l.ExecutedAt)
            .Select(l => new TenantProvisioningLogDto
            {
                Id = l.Id,
                StepName = l.StepName,
                IsSuccess = l.IsSuccess,
                Message = l.Message,
                ExecutedAt = l.ExecutedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<OwnerAccountInfoDto> GetOwnerAccountAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", tenantId);

        var connStr = await _connectionResolver.GetConnectionStringAsync(tenantId, cancellationToken);
        var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connStr).Options;
        await using var tenantDb = new TenantDbContext(options);

        var owner = await tenantDb.Users.AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == SystemRoles.Owner))
            .OrderBy(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("OwnerUser", tenantId);

        return new OwnerAccountInfoDto
        {
            TenantId = tenant.Id,
            CompanyName = tenant.CompanyName,
            OwnerUserId = owner.Id,
            OwnerFullName = $"{owner.FirstName} {owner.LastName}".Trim(),
            CurrentEmail = owner.Email,
            IsLockedOut = owner.LockoutEndsAt.HasValue && owner.LockoutEndsAt.Value > DateTime.UtcNow
        };
    }

    public async Task<TenantMigrationExecutionResponseDto> ApplyMigrationsAsync(
        int tenantId,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .Include(t => t.DatabaseConnection)
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", tenantId);

        if (tenant.DatabaseConnection is null || !tenant.DatabaseConnection.IsProvisioned)
        {
            throw new DomainException("Tenant database is not provisioned.");
        }

        var connectionString = await _connectionResolver
            .GetConnectionStringAsync(tenantId, cancellationToken);
        var applied = await _tenantMigrationService
            .ApplyMigrationsAsync(connectionString, cancellationToken);

        var recordedMigrationIds = await _platformDbContext.TenantSchemaVersions
            .Where(x => x.TenantId == tenantId)
            .Select(x => x.MigrationId)
            .ToHashSetAsync(cancellationToken);

        foreach (var migrationId in applied)
        {
            if (recordedMigrationIds.Contains(migrationId))
            {
                continue;
            }

            _platformDbContext.TenantSchemaVersions.Add(new TenantSchemaVersion
            {
                TenantId = tenantId,
                MigrationId = migrationId,
                AppliedAt = DateTime.UtcNow,
                IsSuccess = true,
                Notes = "Applied by authorized platform migration operation.",
                CreatedBy = actorUserId
            });
        }

        tenant.DatabaseConnection.CurrentSchemaVersion = applied.LastOrDefault() ?? string.Empty;
        tenant.DatabaseConnection.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "Tenant.MigrationsApplied",
            tenantId,
            $"Applied tenant database migrations. Current migration: '{tenant.DatabaseConnection.CurrentSchemaVersion}'.",
            cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        return new TenantMigrationExecutionResponseDto
        {
            TenantId = tenantId,
            AppliedMigrations = applied,
            ExecutedAtUtc = DateTime.UtcNow
        };
    }

    public async Task<TenantCloudDatabaseConfigDto> GetCloudDatabaseConfigAsync(
        int tenantId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _platformDbContext.Tenants.AsNoTracking()
            .AnyAsync(t => t.Id == tenantId, cancellationToken);
        if (!exists) throw new NotFoundException("Tenant", tenantId);

        var endpoint = await _platformDbContext.TenantDatabaseEndpoints
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId
                    && x.Environment == AutoResync.domain.Enums.DatabaseEnvironment.Cloud,
                cancellationToken);

        if (endpoint != null && !string.IsNullOrWhiteSpace(endpoint.EncryptedConnectionString))
        {
            string plain = _connectionResolver.UnprotectConnectionString(endpoint.EncryptedConnectionString);
            return new TenantCloudDatabaseConfigDto
            {
                TenantId = tenantId,
                IsConfigured = true,
                DatabaseName = endpoint.DatabaseName ?? string.Empty,
                ServerHost = endpoint.ServerHost ?? string.Empty,
                ConnectionString = plain,
                IsProvisioned = endpoint.IsProvisioned,
                CurrentSchemaVersion = endpoint.CurrentSchemaVersion,
                ProvisionedAt = endpoint.ProvisionedAt
            };
        }

        var primaryConn = await _platformDbContext.TenantDatabaseConnections
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (primaryConn != null && !string.IsNullOrWhiteSpace(primaryConn.EncryptedConnectionString))
        {
            string plain = _connectionResolver.UnprotectConnectionString(primaryConn.EncryptedConnectionString);
            var builder = new SqlConnectionStringBuilder(plain);
            return new TenantCloudDatabaseConfigDto
            {
                TenantId = tenantId,
                IsConfigured = true,
                DatabaseName = !string.IsNullOrWhiteSpace(primaryConn.DatabaseName) ? primaryConn.DatabaseName : builder.InitialCatalog,
                ServerHost = builder.DataSource ?? string.Empty,
                ConnectionString = plain,
                IsProvisioned = primaryConn.IsProvisioned,
                CurrentSchemaVersion = primaryConn.CurrentSchemaVersion,
                ProvisionedAt = primaryConn.ProvisionedAt
            };
        }

        return new TenantCloudDatabaseConfigDto
        {
            TenantId = tenantId,
            IsConfigured = false
        };
    }

    public async Task<TenantMigrationExecutionResponseDto> ConfigureCloudDatabaseAsync(
        int tenantId,
        ConfigureTenantCloudDatabaseRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", tenantId);

        var builder = new SqlConnectionStringBuilder(request.ConnectionString)
        {
            InitialCatalog = request.DatabaseName.Trim()
        };
        var plainConnection = builder.ConnectionString;

        var endpoint = await _platformDbContext.TenantDatabaseEndpoints
            .FirstOrDefaultAsync(
                x => x.TenantId == tenantId
                    && x.Environment == AutoResync.domain.Enums.DatabaseEnvironment.Cloud,
                cancellationToken);

        if (endpoint == null)
        {
            endpoint = new TenantDatabaseEndpoint
            {
                TenantId = tenantId,
                Environment = AutoResync.domain.Enums.DatabaseEnvironment.Cloud,
                CreatedBy = actorUserId
            };
            _platformDbContext.TenantDatabaseEndpoints.Add(endpoint);
        }

        endpoint.DatabaseName = builder.InitialCatalog;
        endpoint.ServerHost = builder.DataSource;
        endpoint.EncryptedConnectionString = _connectionResolver.ProtectConnectionString(plainConnection);
        endpoint.IsProvisioned = false;
        endpoint.UpdatedBy = actorUserId;
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        var applied = await _tenantMigrationService
            .ApplyMigrationsAsync(plainConnection, cancellationToken);

        endpoint.IsProvisioned = true;
        endpoint.ProvisionedAt = DateTime.UtcNow;
        endpoint.CurrentSchemaVersion = applied.LastOrDefault() ?? string.Empty;
        endpoint.UpdatedBy = actorUserId;
        await AddAuditAsync(
            actorUserId,
            "Tenant.CloudDatabaseConfigured",
            tenantId,
            $"Configured cloud database '{endpoint.DatabaseName}'.",
            cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        return new TenantMigrationExecutionResponseDto
        {
            TenantId = tenantId,
            AppliedMigrations = applied,
            ExecutedAtUtc = DateTime.UtcNow
        };
    }

    public async Task<OwnerAccountInfoDto> RecoverOwnerAccountAsync(
        int tenantId,
        RecoverOwnerAccountRequestDto request,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var hasNewEmail = !string.IsNullOrWhiteSpace(request.NewEmail);
        var hasNewPassword = !string.IsNullOrWhiteSpace(request.NewPassword);

        if (!hasNewEmail && !hasNewPassword)
            throw new DomainException("Provide a new login email and/or a new password to recover the Owner account.");

        var tenant = await _platformDbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", tenantId);

        var connStr = await _connectionResolver.GetConnectionStringAsync(tenantId, cancellationToken);
        var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connStr).Options;
        await using var tenantDb = new TenantDbContext(options);

        var owner = await tenantDb.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == SystemRoles.Owner))
            .OrderBy(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("OwnerUser", tenantId);

        var oldEmail = owner.Email;
        var changes = new List<string>();

        if (hasNewEmail)
        {
            var trimmedEmail = request.NewEmail!.Trim();
            var newNormalized = _accountDirectoryService.NormalizeEmail(trimmedEmail);
            if (!string.Equals(owner.NormalizedEmail, newNormalized, StringComparison.OrdinalIgnoreCase))
            {
                await _accountDirectoryService.EnsureEmailAvailableAsync(trimmedEmail, cancellationToken);

                var dirEntry = await _platformDbContext.AccountDirectory
                    .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.TenantUserId == owner.Id, cancellationToken);
                if (dirEntry != null)
                {
                    dirEntry.NormalizedEmail = newNormalized;
                    dirEntry.IsActive = true;
                }
                else
                {
                    _platformDbContext.AccountDirectory.Add(new AccountDirectory
                    {
                        NormalizedEmail = newNormalized,
                        AccountScope = AccountScope.Tenant,
                        TenantId = tenantId,
                        TenantUserId = owner.Id,
                        IsActive = true
                    });
                }

                owner.Email = trimmedEmail;
                owner.NormalizedEmail = newNormalized;

                var linkedEmp = await tenantDb.Employees.FirstOrDefaultAsync(e => e.UserId == owner.Id, cancellationToken);
                if (linkedEmp != null)
                {
                    linkedEmp.Email = trimmedEmail;
                }

                changes.Add($"email updated ({oldEmail} -> {trimmedEmail})");
            }
        }

        if (hasNewPassword)
        {
            if (request.NewPassword!.Length < 8)
                throw new DomainException("New password must be at least 8 characters long.");

            owner.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
            owner.FailedLoginAttempts = 0;
            owner.LockoutEndsAt = null;
            owner.Status = AccountStatus.Active;
            changes.Add("password reset & lockout cleared");
        }

        owner.UpdatedBy = actorUserId;
        await tenantDb.SaveChangesAsync(cancellationToken);

        await AddAuditAsync(actorUserId, "TenantOwner.Recovered", tenantId,
            $"Recovered Owner account for '{tenant.CompanyName}': {string.Join(", ", changes)}.", cancellationToken);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        return new OwnerAccountInfoDto
        {
            TenantId = tenant.Id,
            CompanyName = tenant.CompanyName,
            OwnerUserId = owner.Id,
            OwnerFullName = $"{owner.FirstName} {owner.LastName}".Trim(),
            CurrentEmail = owner.Email,
            IsLockedOut = false
        };
    }

    private Task AddAuditAsync(int? actorUserId, string action, int tenantId, string details, CancellationToken cancellationToken)
    {
        _platformDbContext.PlatformAuditLogs.Add(new PlatformAuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = "Tenant",
            EntityId = tenantId.ToString(),
            Details = details,
            OccurredAt = DateTime.UtcNow
        });

        return Task.CompletedTask;
    }

    private static TenantDetailDto MapToDetailDto(domain.Entities.Platform.Tenant tenant)
    {
        return new TenantDetailDto
        {
            Id = tenant.Id,
            CompanyName = tenant.CompanyName,
            CompanyCode = tenant.CompanyCode,
            BusinessEmail = tenant.BusinessEmail,
            ContactNumber = tenant.ContactNumber,
            Address = tenant.Address,
            Status = tenant.Status.ToString(),
            ActivatedAt = tenant.ActivatedAt,
            SuspendedAt = tenant.SuspendedAt,
            SuspensionReason = tenant.SuspensionReason,
            IsDatabaseProvisioned = tenant.DatabaseConnection?.IsProvisioned ?? false,
            ProvisionedAt = tenant.DatabaseConnection?.ProvisionedAt,
            CurrentSchemaVersion = tenant.DatabaseConnection?.CurrentSchemaVersion,
            IsDeleted = tenant.IsDeleted,
            CreatedAt = tenant.CreatedAt,
            ProvisioningLogs = tenant.ProvisioningLogs
                .OrderByDescending(l => l.ExecutedAt)
                .Take(20)
                .Select(l => new TenantProvisioningLogDto
                {
                    Id = l.Id,
                    StepName = l.StepName,
                    IsSuccess = l.IsSuccess,
                    Message = l.Message,
                    ExecutedAt = l.ExecutedAt
                })
                .ToList()
        };
    }
}
