using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.Terms;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.Terms;

[ApiController]
[Route("api/platform/terms")]
[HasPermission(Permissions.TermsManage)]
public sealed class TermsController : ControllerBase
{
    private readonly IPlatformAdminService _service;
    private readonly ITenantContext _ctx;

    public TermsController(IPlatformAdminService service, ITenantContext ctx) { _service = service; _ctx = ctx; }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TermsVersionDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _service.GetTermsAsync(search, includeArchived, pageNumber, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<TermsVersionDto>> CreateDraft([FromBody] SaveTermsVersionRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateTermsDraftAsync(request, _ctx.UserId, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TermsVersionDto>> UpdateDraft(int id, [FromBody] SaveTermsVersionRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateTermsDraftAsync(id, request, _ctx.UserId, ct));

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id, CancellationToken ct)
    {
        await _service.PublishTermsAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteTermsAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreTermsAsync(id, _ctx.UserId, ct);
        return NoContent();
    }
}
