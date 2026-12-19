using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Equipment;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Equipment;

[ApiController]
[Route("api/equipment")]
public sealed class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _service;
    public EquipmentController(IEquipmentService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.EquipmentView)]
    public async Task<ActionResult<PagedResult<EquipmentDto>>> GetAll([FromQuery] EquipmentQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.EquipmentView)]
    public async Task<ActionResult<EquipmentDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<ActionResult<EquipmentDto>> Create([FromBody] SaveEquipmentRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<ActionResult<EquipmentDto>> Update(int id, [FromBody] SaveEquipmentRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/add-stock")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<ActionResult<EquipmentDto>> AddStock(int id, [FromBody] AddEquipmentStockRequestDto request, CancellationToken ct)
        => Ok(await _service.AddStockAsync(id, request.QuantityToAdd, ct));

    [HttpPost("{id:int}/deduct-stock")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<ActionResult<EquipmentDto>> DeductStock(int id, [FromBody] DeductEquipmentStockRequestDto request, CancellationToken ct)
        => Ok(await _service.DeductStockAsync(id, request, ct));
}
