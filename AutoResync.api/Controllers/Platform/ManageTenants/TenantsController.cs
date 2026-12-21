using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using AutoResync.infrastructure.Persistence.Tenant.Seeders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Controllers.Platform.Tenants;

[ApiController]
[Route("api/platform/tenants")]
[HasPermission(Permissions.TenantsManage)]
public sealed class TenantsController : ControllerBase
{
    private readonly ITenantManagementService _tenantService;
    private readonly ITenantContext _tenantContext;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantConnectionResolver _connectionResolver;
    private readonly ITenantDatabaseHealthService _databaseHealthService;
    private readonly ITenantMigrationStatusService _migrationStatusService;
    private readonly IInstallationService _installationService;

    public TenantsController(
        ITenantManagementService tenantService,
        ITenantContext tenantContext,
        PlatformDbContext platformDb,
        ITenantConnectionResolver connectionResolver,
        ITenantDatabaseHealthService databaseHealthService,
        ITenantMigrationStatusService migrationStatusService,
        IInstallationService installationService)
    {
        _tenantService = tenantService;
        _tenantContext = tenantContext;
        _platformDb = platformDb;
        _connectionResolver = connectionResolver;
        _databaseHealthService = databaseHealthService;
        _migrationStatusService = migrationStatusService;
        _installationService = installationService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TenantListItemDto>>> GetAll(
        [FromQuery] TenantQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.GetTenantsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TenantDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _tenantService.GetTenantByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<TenantProvisioningResponseDto>> RegisterAndProvision(
        [FromBody] RegisterTenantRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.RegisterAndProvisionAsync(request, _tenantContext.UserId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.TenantId }, result);
    }

    [HttpPost("{id:int}/retry-provisioning")]
    public async Task<ActionResult<TenantProvisioningResponseDto>> RetryProvisioning(
        int id,
        [FromBody] RetryProvisioningRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.RetryProvisioningAsync(id, request, _tenantContext.UserId, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TenantDetailDto>> Update(
        int id,
        [FromBody] UpdateTenantRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.UpdateTenantAsync(id, request, _tenantContext.UserId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        await _tenantService.ActivateTenantAsync(id, _tenantContext.UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/suspend")]
    public async Task<IActionResult> Suspend(
        int id,
        [FromBody] SuspendTenantRequestDto request,
        CancellationToken cancellationToken)
    {
        await _tenantService.SuspendTenantAsync(id, request.Reason, _tenantContext.UserId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken cancellationToken)
    {
        await _tenantService.SoftDeleteTenantAsync(id, _tenantContext.UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        await _tenantService.RestoreTenantAsync(id, _tenantContext.UserId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/provisioning-logs")]
    public async Task<ActionResult<IReadOnlyList<TenantProvisioningLogDto>>> GetProvisioningLogs(
        int id,
        CancellationToken cancellationToken)
    {
        var logs = await _tenantService.GetProvisioningLogsAsync(id, cancellationToken);
        return Ok(logs);
    }

    [HttpGet("{id:int}/database-health")]
    public async Task<ActionResult<TenantDatabaseHealthResult>> GetDatabaseHealth(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _databaseHealthService.CheckAsync(id, cancellationToken));
    }

    [HttpGet("{id:int}/migration-status")]
    public async Task<ActionResult<TenantMigrationStatusResult>> GetMigrationStatus(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _migrationStatusService.GetStatusAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/migrate")]
    public async Task<ActionResult<TenantMigrationExecutionResponseDto>> ApplyMigrations(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.ApplyMigrationsAsync(
            id,
            _tenantContext.UserId,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/cloud-database")]
    public async Task<ActionResult<TenantCloudDatabaseConfigDto>> GetCloudDatabase(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.GetCloudDatabaseConfigAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:int}/cloud-database")]
    public async Task<ActionResult<TenantMigrationExecutionResponseDto>> ConfigureCloudDatabase(
        int id,
        [FromBody] ConfigureTenantCloudDatabaseRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _tenantService.ConfigureCloudDatabaseAsync(
            id,
            request,
            _tenantContext.UserId,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/installations")]
    public async Task<ActionResult<IReadOnlyList<InstallationDto>>> ListInstallations(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _installationService.ListAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/installations")]
    public async Task<ActionResult<InstallationDto>> RegisterInstallation(
        int id,
        [FromBody] RegisterInstallationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _installationService.RegisterAsync(
            id,
            request,
            _tenantContext.UserId,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:int}/installations/{installationId}/revoke")]
    public async Task<IActionResult> RevokeInstallation(
        int id,
        string installationId,
        CancellationToken cancellationToken)
    {
        await _installationService.RevokeAsync(
            id,
            installationId,
            _tenantContext.UserId,
            cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/owner-account")]
    public async Task<ActionResult<OwnerAccountInfoDto>> GetOwnerAccount(int id, CancellationToken cancellationToken)
        => Ok(await _tenantService.GetOwnerAccountAsync(id, cancellationToken));

    [HttpPost("{id:int}/recover-owner")]
    public async Task<ActionResult<OwnerAccountInfoDto>> RecoverOwnerAccount(
        int id,
        [FromBody] RecoverOwnerAccountRequestDto request,
        CancellationToken cancellationToken)
        => Ok(await _tenantService.RecoverOwnerAccountAsync(id, request, _tenantContext.UserId, cancellationToken));

    [HttpPost("seed-demo")]
    public async Task<IActionResult> SeedDemoTransactions(
        [FromQuery] int count = 250,
        [FromQuery] int? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var targetCount = Math.Clamp(count, 50, 500);
        var q = _platformDb.Tenants.AsNoTracking().Where(t => !t.IsDeleted);
        if (tenantId.HasValue) q = q.Where(t => t.Id == tenantId.Value);

        var tenants = await q.OrderBy(t => t.Id).ToListAsync(cancellationToken);
        var results = new List<object>();

        foreach (var t in tenants)
        {
            try
            {
                var latestSub = await _platformDb.Subscriptions
                    .Include(s => s.SubscriptionPlan)
                    .AsNoTracking()
                    .Where(s => s.TenantId == t.Id && !s.IsDeleted)
                    .OrderByDescending(s => s.EndDate)
                    .ThenByDescending(s => s.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                var maxBranches = latestSub?.SubscriptionPlan?.MaxBranches > 0
                    ? latestSub.SubscriptionPlan.MaxBranches
                    : 1;

                var connStr = await _connectionResolver.GetConnectionStringAsync(t.Id, cancellationToken);
                var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connStr).Options;
                await using var tenantDb = new TenantDbContext(options);
                var seeded = await TenantDemoDataSeeder.SeedMainTransactionsAsync(tenantDb, targetCount, cancellationToken, maxBranches);
                results.Add(new { tenantId = t.Id, companyName = t.CompanyName, seededTransactions = seeded, status = "Success" });
            }
            catch (Exception ex)
            {
                results.Add(new { tenantId = t.Id, companyName = t.CompanyName, seededTransactions = 0, status = "Failed", error = ex.Message });
            }
        }

        return Ok(new { targetCount, tenantsProcessed = results.Count, results });
    }
}
