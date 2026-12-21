using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.RepairJobs;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.RepairJobs;

[ApiController]
[Route("api/repair-jobs")]
public sealed class RepairJobsController : ControllerBase
{
    private readonly IRepairJobService _service;
    public RepairJobsController(IRepairJobService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.RepairJobsView)]
    public async Task<ActionResult<PagedResult<RepairJobDto>>> GetAll([FromQuery] RepairJobQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.RepairJobsView)]
    public async Task<ActionResult<RepairJobDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.RepairJobsCreate)]
    public async Task<ActionResult<RepairJobDto>> Create([FromBody] CreateRepairJobRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.RepairJobsUpdate)]
    public async Task<ActionResult<RepairJobDto>> Update(int id, [FromBody] UpdateRepairJobRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpGet("{id:int}/services")]
    [HasPermission(Permissions.RepairJobsView)]
    public async Task<ActionResult<IReadOnlyList<RepairJobServiceItemDto>>> GetServices(int id, CancellationToken ct)
        => Ok(await _service.GetServicesAsync(id, ct));

    [HttpPost("{id:int}/services")]
    [HasPermission(Permissions.RepairJobsUpdate)]
    public async Task<ActionResult<RepairJobDto>> AddService(int id, [FromBody] AddRepairServiceRequestDto request, CancellationToken ct)
        => Ok(await _service.AddServiceAsync(id, request, ct));

    [HttpPost("{id:int}/status")]
    [HasPermission(Permissions.RepairJobsUpdateStatus)]
    public async Task<ActionResult<RepairJobDto>> UpdateStatus(int id, [FromBody] UpdateRepairStatusRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateStatusAsync(id, request, ct));

    [HttpPost("{id:int}/assign")]
    [HasPermission(Permissions.RepairJobsAssign)]
    public async Task<ActionResult<RepairJobDto>> AssignMechanic(int id, [FromBody] AssignMechanicRequestDto request, CancellationToken ct)
        => Ok(await _service.AssignMechanicAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.RepairJobsSoftDelete)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.RepairJobsSoftDelete)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }
}
