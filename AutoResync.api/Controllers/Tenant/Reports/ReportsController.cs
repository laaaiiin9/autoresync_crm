using System.Security.Claims;
using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.api.Services.BusinessIntelligence;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Reports;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly IKpiService _kpiService;
    private readonly IChartService _chartService;
    private readonly IReportService _reportService;
    private readonly IRoleDashboardService _dashboardService;
    private readonly ISimpleRetentionService _retentionService;

    public ReportsController(
        IKpiService kpiService,
        IChartService chartService,
        IReportService reportService,
        IRoleDashboardService dashboardService,
        ISimpleRetentionService retentionService)
    {
        _kpiService = kpiService;
        _chartService = chartService;
        _reportService = reportService;
        _dashboardService = dashboardService;
        _retentionService = retentionService;
    }

    /// <summary>
    /// Role-scoped Dashboard endpoint returning only the KPIs and charts appropriate
    /// for the authenticated user's role (Owner sees overall business analytics).
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize]
    public async Task<ActionResult<RoleDashboardResponseDto>> GetRoleDashboard(
        [FromQuery] BiFilterQueryDto filter,
        CancellationToken ct)
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        return Ok(await _dashboardService.GetDashboardAsync(filter, roles, ct));
    }

    [HttpGet("kpis")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<KpiSummaryDto>> GetKpis([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _kpiService.GetKpisAsync(filter, ct));

    [HttpGet("charts/revenue-trend")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> RevenueTrend([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetRevenueTrendAsync(filter, ct));

    [HttpGet("charts/repair-status")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> RepairStatus([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetRepairJobsByStatusAsync(filter, ct));

    [HttpGet("charts/revenue-by-branch")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> RevenueByBranch([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetRevenueByBranchAsync(filter, ct));

    [HttpGet("charts/revenue-by-service")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> RevenueByService([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetRevenueByServiceCategoryAsync(filter, ct));

    [HttpGet("charts/mechanic-workload")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> MechanicWorkload([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetMechanicWorkloadAsync(filter, ct));

    [HttpGet("charts/customer-trends")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<BiChartResponseDto>> CustomerTrends([FromQuery] BiFilterQueryDto filter, CancellationToken ct)
        => Ok(await _chartService.GetCustomerAcquisitionAndRetentionAsync(filter, ct));

    [HttpGet("detailed/{reportType}")]
    [HasPermission(Permissions.ReportsView)]
    public async Task<ActionResult<DetailedReportResponseDto>> DetailedReport(
        string reportType,
        [FromQuery] BiFilterQueryDto filter,
        CancellationToken ct)
        => Ok(await _reportService.GenerateReportAsync(reportType, filter, ct));

    [HttpGet("retention/candidates")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<IReadOnlyList<SimpleRetentionCandidateDto>>> RetentionCandidates(
        [FromQuery] int? branchId,
        CancellationToken ct)
        => Ok(await _retentionService.GetCandidatesAsync(branchId, ct));

    [HttpPost("retention/actions")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<IActionResult> ExecuteRetentionAction(
        [FromBody] ExecuteSimpleRetentionRequestDto request,
        CancellationToken ct)
    {
        await _retentionService.ExecuteActionAsync(request, ct);
        return NoContent();
    }

    [HttpGet("retention/history")]
    [HasPermission(Permissions.BusinessIntelligenceView)]
    public async Task<ActionResult<IReadOnlyList<SimpleRetentionLogDto>>> RetentionHistory(CancellationToken ct)
        => Ok(await _retentionService.GetHistoryAsync(ct));
}
