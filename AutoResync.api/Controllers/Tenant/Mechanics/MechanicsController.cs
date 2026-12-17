using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.RepairJobs;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Mechanics;

[ApiController]
[Route("api/mechanics")]
public sealed class MechanicsController : ControllerBase
{
    private readonly IRepairJobService _repairJobService;
    public MechanicsController(IRepairJobService repairJobService) => _repairJobService = repairJobService;

    [HttpGet("workload")]
    [HasPermission(Permissions.RepairJobsView)]
    public async Task<ActionResult<IReadOnlyList<MechanicWorkloadDto>>> GetWorkload([FromQuery] int? branchId, CancellationToken ct)
        => Ok(await _repairJobService.GetMechanicWorkloadsAsync(branchId, ct));
}
