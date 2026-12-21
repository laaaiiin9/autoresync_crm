using AutoResync.api.DTOs.Tenant;
using AutoResync.api.Interfaces.Tenant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant;

[ApiController]
[Authorize]
[Route("api/sync")]
[Route("api/synchronization")]
public sealed class SyncController : ControllerBase
{
    private readonly ISyncService _syncService;

    public SyncController(ISyncService syncService)
    {
        _syncService = syncService;
    }

    [HttpGet("status")]
    public async Task<ActionResult<SyncStatusSummaryDto>> GetStatus(
        [FromQuery] string? nodeId = null,
        CancellationToken ct = default)
    {
        var result = await _syncService.GetStatusAsync(nodeId ?? "Desktop-Local", ct);
        return Ok(result);
    }

    [HttpPost("push")]
    public async Task<ActionResult<SyncPushResponseDto>> Push(
        [FromBody] SyncPushRequestDto request,
        CancellationToken ct = default)
    {
        var result = await _syncService.PushAsync(request, ct);
        return Ok(result);
    }

    [HttpGet("pull")]
    public async Task<ActionResult<SyncPullResponseDto>> Pull(
        [FromQuery] string? nodeId = null,
        [FromQuery] DateTime? sinceUtc = null,
        CancellationToken ct = default)
    {
        var result = await _syncService.PullAsync(nodeId ?? "Desktop-Local", sinceUtc, ct);
        return Ok(result);
    }

    [HttpGet("conflicts")]
    public async Task<ActionResult<List<SyncConflictDto>>> GetConflicts(
        [FromQuery] bool includeResolved = false,
        CancellationToken ct = default)
    {
        var result = await _syncService.GetConflictsAsync(includeResolved, ct);
        return Ok(result);
    }

    [HttpPost("conflicts/{id:int}/resolve")]
    public async Task<ActionResult<SyncConflictDto>> ResolveConflict(
        int id,
        [FromBody] ResolveSyncConflictRequestDto request,
        CancellationToken ct = default)
    {
        var result = await _syncService.ResolveConflictAsync(id, request, ct);
        return Ok(result);
    }
}
