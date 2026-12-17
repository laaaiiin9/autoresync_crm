using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.Tenants;

[ApiController]
[Route("api/platform/tenants")]
[HasPermission(Permissions.TenantsManage)]
public sealed class TenantsController : ControllerBase
{
    private readonly ITenantManagementService _tenantService;
    private readonly ITenantContext _tenantContext;

    public TenantsController(ITenantManagementService tenantService, ITenantContext tenantContext)
    {
        _tenantService = tenantService;
        _tenantContext = tenantContext;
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

    [HttpGet("{id:int}/owner-account")]
    public async Task<ActionResult<OwnerAccountInfoDto>> GetOwnerAccount(int id, CancellationToken cancellationToken)
        => Ok(await _tenantService.GetOwnerAccountAsync(id, cancellationToken));

    [HttpPost("{id:int}/recover-owner")]
    public async Task<ActionResult<OwnerAccountInfoDto>> RecoverOwnerAccount(
        int id,
        [FromBody] RecoverOwnerAccountRequestDto request,
        CancellationToken cancellationToken)
        => Ok(await _tenantService.RecoverOwnerAccountAsync(id, request, _tenantContext.UserId, cancellationToken));
}
