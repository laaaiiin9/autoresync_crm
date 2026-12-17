using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Feedback;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Feedback;

[ApiController]
[Route("api/feedback")]
[HasPermission(Permissions.FeedbackManage)]
public sealed class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _service;
    public FeedbackController(IFeedbackService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<FeedbackDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? isComplaint = null,
        [FromQuery] int? branchId = null,
        [FromQuery] int? rating = null,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetAllAsync(search, isComplaint, branchId, rating, includeArchived, pageNumber, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<FeedbackDto>> Create([FromBody] SaveFeedbackRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateAsync(request, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FeedbackDto>> Update(int id, [FromBody] SaveFeedbackRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }
}
