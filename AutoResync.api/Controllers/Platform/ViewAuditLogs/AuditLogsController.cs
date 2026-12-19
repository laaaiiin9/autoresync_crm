using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Platform.AuditLogs;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Platform.AuditLogs;

[ApiController]
[Route("api/platform")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IPlatformAdminService _service;
    private readonly ITenantContext _ctx;

    public AuditLogsController(IPlatformAdminService service, ITenantContext ctx) { _service = service; _ctx = ctx; }

    [HttpGet("overview")]
    [HasPermission(Permissions.PlatformOverviewView)]
    public async Task<ActionResult<PlatformOverviewDto>> GetOverview(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? period = "monthly",
        CancellationToken ct = default)
        => Ok(await _service.GetOverviewAsync(startDate, endDate, period, ct));

    [HttpGet("audit-logs")]
    [HasPermission(Permissions.PlatformAuditLogsView)]
    public async Task<ActionResult<PagedResult<PlatformAuditLogDto>>> GetAuditLogs(
        [FromQuery] string? search, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _service.GetAuditLogsAsync(search, pageNumber, pageSize, ct));

    [HttpGet("settings")]
    [HasPermission(Permissions.PlatformSettingsManage)]
    public async Task<ActionResult<PagedResult<PlatformSettingDto>>> GetSettings(
        [FromQuery] string? search, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _service.GetSettingsAsync(search, pageNumber, pageSize, ct));

    [HttpPost("settings")]
    [HasPermission(Permissions.PlatformSettingsManage)]
    public async Task<ActionResult<PlatformSettingDto>> SaveSetting([FromBody] SavePlatformSettingRequestDto request, CancellationToken ct)
        => Ok(await _service.UpsertSettingAsync(request, _ctx.UserId, ct));
}
