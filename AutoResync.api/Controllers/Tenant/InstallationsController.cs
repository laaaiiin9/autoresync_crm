using AutoResync.api.DTOs.Platform.Tenants;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant;

[ApiController]
[Authorize]
[Route("api/installations")]
public sealed class InstallationsController : ControllerBase
{
    private readonly IInstallationService _installationService;
    private readonly ITenantContext _tenantContext;

    public InstallationsController(
        IInstallationService installationService,
        ITenantContext tenantContext)
    {
        _installationService = installationService;
        _tenantContext = tenantContext;
    }

    [HttpPost("heartbeat")]
    public async Task<ActionResult<InstallationDto>> Heartbeat(
        [FromBody] InstallationHeartbeatRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Forbid();
        }

        return Ok(await _installationService.HeartbeatAsync(
            _tenantContext.TenantId.Value,
            request,
            cancellationToken));
    }
}
