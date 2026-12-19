using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Equipment;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.EquipmentRequests;

[ApiController]
[Route("api/equipment-requests")]
public sealed class EquipmentRequestsController : ControllerBase
{
    private readonly IEquipmentService _service;
    public EquipmentRequestsController(IEquipmentService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.EquipmentView)]
    public async Task<ActionResult<PagedResult<EquipmentRequestDto>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetRequestsAsync(pageNumber, pageSize, ct));

    [HttpPost]
    [HasPermission(Permissions.EquipmentRequest)]
    public async Task<ActionResult<EquipmentRequestDto>> Create([FromBody] CreateEquipmentRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateRequestAsync(request, ct));

    [HttpPost("{id:int}/approve")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        await _service.ApproveRequestAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/submit-return")]
    [HasPermission(Permissions.EquipmentReturn)]
    public async Task<IActionResult> SubmitReturn(int id, CancellationToken ct)
    {
        await _service.SubmitReturnAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/return")]
    [HasPermission(Permissions.EquipmentManage)]
    public async Task<IActionResult> Return(int id, [FromBody] VerifyEquipmentReturnDto? request, CancellationToken ct)
    {
        await _service.ReturnRequestAsync(id, request, ct);
        return NoContent();
    }
}
