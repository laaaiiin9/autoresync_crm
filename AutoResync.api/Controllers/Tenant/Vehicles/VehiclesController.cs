using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Vehicles;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Vehicles;

[ApiController]
[Route("api/vehicles")]
public sealed class VehiclesController : ControllerBase
{
    private readonly IVehicleService _service;
    public VehiclesController(IVehicleService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.VehiclesView)]
    public async Task<ActionResult<PagedResult<VehicleDto>>> GetAll([FromQuery] VehicleQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.VehiclesView)]
    public async Task<ActionResult<VehicleDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.VehiclesCreate)]
    public async Task<ActionResult<VehicleDto>> Create([FromBody] SaveVehicleRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.VehiclesUpdate)]
    public async Task<ActionResult<VehicleDto>> Update(int id, [FromBody] SaveVehicleRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.VehiclesSoftDelete)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.VehiclesRestore)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }
}
