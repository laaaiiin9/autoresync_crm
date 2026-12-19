using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Branches;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Branches;

[ApiController]
[Route("api/branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly IBranchService _service;
    public BranchesController(IBranchService service) => _service = service;

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<PagedResult<BranchDto>>> GetAll([FromQuery] BranchQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("plan-limit")]
    [Authorize]
    public async Task<ActionResult<BranchPlanLimitDto>> GetPlanLimit(CancellationToken ct)
        => Ok(await _service.GetPlanLimitAsync(ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<ActionResult<BranchDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<ActionResult<BranchDto>> Create([FromBody] SaveBranchRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<ActionResult<BranchDto>> Update(int id, [FromBody] SaveBranchRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.BranchesManage)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }
}
