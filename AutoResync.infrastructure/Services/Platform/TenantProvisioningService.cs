using AutoResync.domain.Common;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using AutoResync.infrastructure.Persistence.Tenant.Seeders;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TenantEntity = AutoResync.domain.Entities.Platform.Tenant;

namespace AutoResync.infrastructure.Services.Platform;

/// <summary>
/// Orchestrates idempotent, retryable database-per-tenant provisioning:
/// 1. Validates uniqueness (CompanyCode, BusinessEmail, global InitialOwnerEmail)
/// 2. Creates Tenant + initial Subscription + encrypted TenantDatabaseConnection
/// 3. Creates the isolated tenant database & applies EF Core migrations
/// 4. Seeds default RBAC roles/permissions & Main Branch
/// 5. Creates the initial Owner account + AccountDirectory mapping
/// 6. Records provisioning & schema logs, activating the tenant only after full success
/// </summary>
public sealed class TenantProvisioningService : ITenantProvisioningService
{
    private readonly PlatformDbContext _platformDbContext;
    private readonly IAccountDirectoryService _accountDirectoryService;
    private readonly ITenantConnectionResolver _connectionResolver;
    private readonly ITenantMigrationService _migrationService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IConfiguration _configuration;

    public TenantProvisioningService(
        PlatformDbContext platformDbContext,
        IAccountDirectoryService accountDirectoryService,
        ITenantConnectionResolver connectionResolver,
        ITenantMigrationService migrationService,
        IPasswordHasher passwordHasher,
        IConfiguration configuration)
    {
        _platformDbContext = platformDbContext;
        _accountDirectoryService = accountDirectoryService;
        _connectionResolver = connectionResolver;
        _migrationService = migrationService;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task<TenantProvisioningResult> RegisterAndProvisionTenantAsync(
        TenantRegistrationModel model,
        CancellationToken cancellationToken = default)
    {
        var normalizedCompanyCode = model.CompanyCode.Trim().ToUpperInvariant();
        var normalizedBusinessEmail = model.BusinessEmail.Trim().ToLowerInvariant();

        // 1. Validate uniqueness and plan existence
        if (await _platformDbContext.Tenants.IgnoreQueryFilters()
            .AnyAsync(t => t.CompanyCode == normalizedCompanyCode, cancellationToken))
        {
            throw new ConflictException($"Company code '{normalizedCompanyCode}' is already in use.");
        }

        if (await _platformDbContext.Tenants.IgnoreQueryFilters()
            .AnyAsync(t => t.BusinessEmail.ToLower() == normalizedBusinessEmail, cancellationToken))
        {
            throw new ConflictException($"Business email '{model.BusinessEmail}' is already registered.");
        }

        await _accountDirectoryService.EnsureEmailAvailableAsync(model.InitialOwnerEmail, cancellationToken);

        var plan = await _platformDbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == model.SubscriptionPlanId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), model.SubscriptionPlanId);

        // 2. Create Tenant record (PendingProvisioning until all steps succeed)
        var tenant = new TenantEntity
        {
            CompanyName = model.CompanyName.Trim(),
            CompanyCode = normalizedCompanyCode,
            BusinessEmail = model.BusinessEmail.Trim(),
            ContactNumber = model.ContactNumber.Trim(),
            Address = model.Address.Trim(),
            Status = TenantStatus.PendingProvisioning,
            CreatedBy = model.ActorUserId
        };

        _platformDbContext.Tenants.Add(tenant);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        await LogStepAsync(tenant.Id, "CreateTenantRecord", true, $"Created tenant '{tenant.CompanyName}' ({tenant.CompanyCode}).", cancellationToken);

        // 3. Create initial Subscription (Pending until provisioning completes)
        var now = DateTime.UtcNow;
        var (price, endDate) = CalculateSubscriptionTerms(plan, model.BillingPeriod, now);

        var subscription = new Subscription
        {
            TenantId = tenant.Id,
            SubscriptionPlanId = plan.Id,
            BillingPeriod = model.BillingPeriod,
            Status = SubscriptionStatus.Pending,
            StartDate = now,
            EndDate = endDate,
            PriceAmount = price,
            AutoRenew = true,
            CreatedBy = model.ActorUserId
        };

        _platformDbContext.Subscriptions.Add(subscription);
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        // 4. Execute idempotent database & owner provisioning pipeline
        return await ExecuteProvisioningPipelineAsync(
            tenant,
            model.InitialOwnerFirstName,
            model.InitialOwnerLastName,
            model.InitialOwnerEmail,
            model.InitialOwnerPassword,
            model.ActorUserId,
            cancellationToken);
    }

    public async Task<TenantProvisioningResult> RetryProvisioningAsync(
        int tenantId,
        string initialOwnerFirstName,
        string initialOwnerLastName,
        string initialOwnerEmail,
        string initialOwnerPassword,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _platformDbContext.Tenants
            .Include(t => t.DatabaseConnection)
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", tenantId);

        return await ExecuteProvisioningPipelineAsync(
            tenant,
            initialOwnerFirstName,
            initialOwnerLastName,
            initialOwnerEmail,
            initialOwnerPassword,
            actorUserId,
            cancellationToken);
    }

    private async Task<TenantProvisioningResult> ExecuteProvisioningPipelineAsync(
        TenantEntity tenant,
        string ownerFirstName,
        string ownerLastName,
        string ownerEmail,
        string ownerPassword,
        int? actorUserId,
        CancellationToken cancellationToken)
    {
        // Step A: Ensure TenantDatabaseConnection exists with encrypted connection string
        // Supports pre-created cloud databases (e.g. MonsterASP Tenant A, B, C) via "TenantDatabasePool",
        // falling back to dynamic local SQL Server creation ("AutoResync_Cloud_Tenant_001") when pool is not configured.
        var dbConn = await _platformDbContext.TenantDatabaseConnections
            .FirstOrDefaultAsync(c => c.TenantId == tenant.Id, cancellationToken);

        string plainTenantConnection;
        string databaseName;

        if (dbConn is not null)
        {
            plainTenantConnection = _connectionResolver.UnprotectConnectionString(dbConn.EncryptedConnectionString);
            databaseName = dbConn.DatabaseName;
        }
        else
        {
            var configuredPool = _configuration.GetSection("TenantDatabasePool")
                .GetChildren()
                .Select(c => c.Value)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!)
                .ToList();

            if (configuredPool.Count > 0)
            {
                var usedDbNames = await _platformDbContext.TenantDatabaseConnections
                    .AsNoTracking()
                    .Select(c => c.DatabaseName)
                    .ToListAsync(cancellationToken);

                string? selectedConn = null;
                string? selectedDbName = null;
                string? selectedHost = null;

                foreach (var candidate in configuredPool)
                {
                    var cb = new SqlConnectionStringBuilder(candidate);
                    if (!usedDbNames.Contains(cb.InitialCatalog, StringComparer.OrdinalIgnoreCase))
                    {
                        selectedConn = cb.ConnectionString;
                        selectedDbName = cb.InitialCatalog;
                        selectedHost = cb.DataSource;
                        break;
                    }
                }

                if (string.IsNullOrWhiteSpace(selectedConn) || string.IsNullOrWhiteSpace(selectedDbName))
                {
                    throw new DomainException("All pre-configured cloud tenant databases in TenantDatabasePool are already assigned.");
                }

                plainTenantConnection = selectedConn;
                databaseName = selectedDbName;

                dbConn = new TenantDatabaseConnection
                {
                    TenantId = tenant.Id,
                    DatabaseName = databaseName,
                    ServerHost = selectedHost ?? string.Empty,
                    EncryptedConnectionString = _connectionResolver.ProtectConnectionString(plainTenantConnection),
                    IsProvisioned = false,
                    CreatedBy = actorUserId
                };
            }
            else
            {
                databaseName = $"AutoResync_Cloud_Tenant_{tenant.Id:D3}";
                var baseConnection = _configuration.GetConnectionString("TenantProvisioningBase")
                    ?? _configuration.GetConnectionString("PlatformConnection")
                    ?? throw new InvalidOperationException("ConnectionStrings:TenantProvisioningBase is not configured.");

                var builder = new SqlConnectionStringBuilder(baseConnection)
                {
                    InitialCatalog = databaseName
                };
                plainTenantConnection = builder.ConnectionString;

                dbConn = new TenantDatabaseConnection
                {
                    TenantId = tenant.Id,
                    DatabaseName = databaseName,
                    ServerHost = builder.DataSource,
                    EncryptedConnectionString = _connectionResolver.ProtectConnectionString(plainTenantConnection),
                    IsProvisioned = false,
                    CreatedBy = actorUserId
                };
            }

            _platformDbContext.TenantDatabaseConnections.Add(dbConn);
            await _platformDbContext.SaveChangesAsync(cancellationToken);
        }

        // Step B: Create database and apply TenantDbContext migrations
        IReadOnlyList<string> appliedMigrations;
        try
        {
            appliedMigrations = await _migrationService.ApplyMigrationsAsync(plainTenantConnection, cancellationToken);
            await LogStepAsync(tenant.Id, "ApplyTenantMigrations", true, $"Applied {appliedMigrations.Count} migration(s) to '{databaseName}'.", cancellationToken);
        }
        catch (Exception ex)
        {
            await LogStepAsync(tenant.Id, "ApplyTenantMigrations", false, ex.Message, cancellationToken);
            throw new DomainException($"Failed to create or migrate tenant database '{databaseName}': {ex.Message}", ex);
        }

        // Record schema versions idempotently
        var existingVersions = await _platformDbContext.TenantSchemaVersions
            .Where(v => v.TenantId == tenant.Id)
            .Select(v => v.MigrationId)
            .ToListAsync(cancellationToken);

        foreach (var migrationId in appliedMigrations)
        {
            if (!existingVersions.Contains(migrationId, StringComparer.OrdinalIgnoreCase))
            {
                _platformDbContext.TenantSchemaVersions.Add(new TenantSchemaVersion
                {
                    TenantId = tenant.Id,
                    MigrationId = migrationId,
                    AppliedAt = DateTime.UtcNow,
                    IsSuccess = true
                });
            }
        }
        dbConn.CurrentSchemaVersion = appliedMigrations.LastOrDefault() ?? string.Empty;
        await _platformDbContext.SaveChangesAsync(cancellationToken);

        // Step C: Seed default RBAC roles/permissions, Main Branch, and initial Owner inside tenant DB
        int ownerUserId;
        try
        {
            var tenantOptions = new DbContextOptionsBuilder<TenantDbContext>()
                .UseSqlServer(plainTenantConnection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Tenant"))
                .Options;

            await using var tenantDb = new TenantDbContext(tenantOptions);

            await TenantRbacSeeder.SeedAsync(tenantDb, cancellationToken);
            await LogStepAsync(tenant.Id, "SeedTenantRbac", true, "Seeded default roles and permissions.", cancellationToken);

            // Seed default Main Branch idempotently
            var mainBranch = await tenantDb.Branches.FirstOrDefaultAsync(b => b.Code == "MAIN", cancellationToken);
            if (mainBranch is null)
            {
                mainBranch = new Branch
                {
                    Name = "Main Branch",
                    Code = "MAIN",
                    Address = tenant.Address,
                    ContactNumber = tenant.ContactNumber,
                    Email = tenant.BusinessEmail,
                    IsActive = true
                };
                tenantDb.Branches.Add(mainBranch);
                await tenantDb.SaveChangesAsync(cancellationToken);
            }

            // Create initial Owner user idempotently
            var normalizedOwnerEmail = _accountDirectoryService.NormalizeEmail(ownerEmail);
            var ownerUser = await tenantDb.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedOwnerEmail, cancellationToken);

            if (ownerUser is null)
            {
                ownerUser = new User
                {
                    FirstName = ownerFirstName.Trim(),
                    LastName = ownerLastName.Trim(),
                    Email = ownerEmail.Trim(),
                    NormalizedEmail = normalizedOwnerEmail,
                    PasswordHash = _passwordHasher.HashPassword(ownerPassword),
                    Status = AccountStatus.Active
                };
                tenantDb.Users.Add(ownerUser);
                await tenantDb.SaveChangesAsync(cancellationToken);

                var ownerRole = await tenantDb.Roles.FirstAsync(r => r.Name == SystemRoles.Owner, cancellationToken);
                tenantDb.UserRoles.Add(new UserRole
                {
                    UserId = ownerUser.Id,
                    RoleId = ownerRole.Id
                });

                tenantDb.UserBranches.Add(new UserBranch
                {
                    UserId = ownerUser.Id,
                    BranchId = mainBranch.Id,
                    IsPrimary = true
                });

                tenantDb.Employees.Add(new Employee
                {
                    UserId = ownerUser.Id,
                    BranchId = mainBranch.Id,
                    EmployeeCode = "EMP-0001",
                    FirstName = ownerUser.FirstName,
                    LastName = ownerUser.LastName,
                    Email = ownerUser.Email,
                    ContactNumber = tenant.ContactNumber,
                    Position = SystemRoles.Owner,
                    HireDate = DateTime.UtcNow.Date,
                    IsActive = true
                });

                await tenantDb.SaveChangesAsync(cancellationToken);
            }

            ownerUserId = ownerUser.Id;
            await LogStepAsync(tenant.Id, "CreateInitialOwner", true, $"Provisioned initial Owner '{ownerUser.Email}' (UserId={ownerUserId}).", cancellationToken);
        }
        catch (Exception ex)
        {
            await LogStepAsync(tenant.Id, "SeedAndCreateOwner", false, ex.Message, cancellationToken);
            throw new DomainException($"Failed to seed tenant defaults or initial owner: {ex.Message}", ex);
        }

        // Step D: Ensure AccountDirectory entry exists for unified login (no tenant code!)
        var existingDir = await _accountDirectoryService.FindByEmailAsync(ownerEmail, cancellationToken);
        if (existingDir is null)
        {
            await _accountDirectoryService.RegisterTenantAccountAsync(ownerEmail, tenant.Id, ownerUserId, cancellationToken);
            await LogStepAsync(tenant.Id, "RegisterAccountDirectory", true, $"Registered '{ownerEmail}' in AccountDirectory.", cancellationToken);
        }

        // Step E: Mark database provisioned, activate tenant & pending subscription
        dbConn.IsProvisioned = true;
        dbConn.ProvisionedAt = DateTime.UtcNow;

        tenant.Status = TenantStatus.Active;
        tenant.ActivatedAt = DateTime.UtcNow;
        tenant.UpdatedBy = actorUserId;

        var pendingSub = await _platformDbContext.Subscriptions
            .Where(s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.Pending)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (pendingSub is not null)
        {
            pendingSub.Status = SubscriptionStatus.Active;
            _platformDbContext.SubscriptionHistory.Add(new SubscriptionHistory
            {
                SubscriptionId = pendingSub.Id,
                PreviousStatus = SubscriptionStatus.Pending,
                NewStatus = SubscriptionStatus.Active,
                Action = "ActivatedOnProvisioning",
                Remarks = "Subscription activated after successful tenant database provisioning."
            });
        }

        _platformDbContext.PlatformAuditLogs.Add(new PlatformAuditLog
        {
            ActorUserId = actorUserId,
            Action = "Tenant.Provisioned",
            EntityName = "Tenant",
            EntityId = tenant.Id.ToString(),
            Details = $"Provisioned tenant '{tenant.CompanyName}' with database '{databaseName}' and owner '{ownerEmail}'."
        });

        await _platformDbContext.SaveChangesAsync(cancellationToken);
        await LogStepAsync(tenant.Id, "ActivateTenant", true, "Tenant activated and ready for unified login.", cancellationToken);

        return new TenantProvisioningResult(
            TenantId: tenant.Id,
            CompanyName: tenant.CompanyName,
            CompanyCode: tenant.CompanyCode,
            DatabaseName: databaseName,
            Status: tenant.Status,
            InitialOwnerUserId: ownerUserId,
            InitialOwnerEmail: ownerEmail.Trim(),
            IsProvisioned: true,
            AppliedMigrations: appliedMigrations);
    }

    private static (decimal Price, DateTime EndDate) CalculateSubscriptionTerms(
        SubscriptionPlan plan,
        BillingPeriod billingPeriod,
        DateTime startDate)
    {
        return billingPeriod switch
        {
            BillingPeriod.Monthly => (plan.MonthlyPrice, startDate.AddMonths(1)),
            BillingPeriod.Quarterly => (plan.QuarterlyPrice, startDate.AddMonths(3)),
            BillingPeriod.Yearly => (plan.YearlyPrice, startDate.AddYears(1)),
            _ => (plan.MonthlyPrice, startDate.AddMonths(1))
        };
    }

    private async Task LogStepAsync(
        int tenantId,
        string stepName,
        bool isSuccess,
        string message,
        CancellationToken cancellationToken)
    {
        _platformDbContext.TenantProvisioningLogs.Add(new TenantProvisioningLog
        {
            TenantId = tenantId,
            StepName = stepName,
            IsSuccess = isSuccess,
            Message = message,
            ExecutedAt = DateTime.UtcNow
        });

        await _platformDbContext.SaveChangesAsync(cancellationToken);
    }
}
