using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.Subscriptions;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.Subscriptions;

[ApiController]
[Route("api/platform/subscription-plans")]
[HasPermission(Permissions.SubscriptionsManage)]
public sealed class SubscriptionPlansController : ControllerBase
{
    private readonly IPlatformAdminService _service;
    private readonly ITenantContext _ctx;

    public SubscriptionPlansController(IPlatformAdminService service, ITenantContext ctx) { _service = service; _ctx = ctx; }

    [HttpGet]
    public async Task<ActionResult<PagedResult<SubscriptionPlanDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _service.GetPlansAsync(search, includeArchived, pageNumber, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<SubscriptionPlanDto>> Create([FromBody] SaveSubscriptionPlanRequestDto request, CancellationToken ct)
        => Ok(await _service.CreatePlanAsync(request, _ctx.UserId, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubscriptionPlanDto>> Update(int id, [FromBody] SaveSubscriptionPlanRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdatePlanAsync(id, request, _ctx.UserId, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeletePlanAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestorePlanAsync(id, _ctx.UserId, ct);
        return NoContent();
    }
}
