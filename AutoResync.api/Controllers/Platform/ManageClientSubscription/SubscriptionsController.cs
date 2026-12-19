using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.Subscriptions;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.Subscriptions;

[ApiController]
[Route("api/platform/subscriptions")]
[HasPermission(Permissions.SubscriptionsManage)]
public sealed class SubscriptionsController : ControllerBase
{
    private readonly IPlatformAdminService _service;
    private readonly ITenantContext _ctx;

    public SubscriptionsController(IPlatformAdminService service, ITenantContext ctx) { _service = service; _ctx = ctx; }

    [HttpGet]
    public async Task<ActionResult<PagedResult<SubscriptionDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _service.GetSubscriptionsAsync(search, includeArchived, pageNumber, pageSize, ct));

    [HttpGet("payments")]
    public async Task<ActionResult<PagedResult<SubscriptionPaymentHistoryDto>>> GetPayments(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetSubscriptionPaymentsAsync(search, pageNumber, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<SubscriptionDto>> Create([FromBody] CreateSubscriptionRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateSubscriptionAsync(request, _ctx.UserId, ct));

    [HttpPut("{id:int}/change-plan")]
    public async Task<ActionResult<SubscriptionDto>> ChangePlan(int id, [FromBody] ChangeSubscriptionPlanRequestDto request, CancellationToken ct)
        => Ok(await _service.ChangeSubscriptionPlanAsync(id, request, _ctx.UserId, ct));

    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> RecordPayment(int id, [FromBody] RecordSubscriptionPaymentRequestDto request, CancellationToken ct)
    {
        await _service.RecordSubscriptionPaymentAsync(id, request, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/suspend")]
    public async Task<IActionResult> Suspend(int id, CancellationToken ct)
    {
        await _service.SuspendSubscriptionAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/reactivate")]
    public async Task<IActionResult> Reactivate(int id, CancellationToken ct)
    {
        await _service.ReactivateSubscriptionAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteSubscriptionAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreSubscriptionAsync(id, _ctx.UserId, ct);
        return NoContent();
    }
}
