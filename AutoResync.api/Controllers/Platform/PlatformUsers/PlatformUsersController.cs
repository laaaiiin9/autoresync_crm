using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.PlatformUsers;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.PlatformUsers;

[ApiController]
[Route("api/platform/users")]
[HasPermission(Permissions.PlatformUsersManage)]
public sealed class PlatformUsersController : ControllerBase
{
    private readonly IPlatformAdminService _service;
    private readonly ITenantContext _ctx;

    public PlatformUsersController(IPlatformAdminService service, ITenantContext ctx) { _service = service; _ctx = ctx; }

    [HttpGet]
    public async Task<ActionResult<PagedResult<PlatformUserDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _service.GetPlatformUsersAsync(search, includeArchived, pageNumber, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<PlatformUserDto>> Create([FromBody] CreatePlatformUserRequestDto request, CancellationToken ct)
        => Ok(await _service.CreatePlatformUserAsync(request, _ctx.UserId, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PlatformUserDto>> Update(int id, [FromBody] UpdatePlatformUserRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdatePlatformUserAsync(id, request, _ctx.UserId, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeletePlatformUserAsync(id, _ctx.UserId, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestorePlatformUserAsync(id, _ctx.UserId, ct);
        return NoContent();
    }
}
