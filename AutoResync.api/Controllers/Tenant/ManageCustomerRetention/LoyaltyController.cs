using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Loyalty;

[ApiController]
[Route("api/loyalty")]
[HasPermission(Permissions.LoyaltyManage)]
public sealed class LoyaltyController : ControllerBase
{
    private readonly ILoyaltyService _service;
    public LoyaltyController(ILoyaltyService service) => _service = service;

    [HttpGet("programs")]
    public async Task<ActionResult<PagedResult<LoyaltyProgramDto>>> GetPrograms(
        [FromQuery] string? search,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetProgramsAsync(search, includeArchived, pageNumber, pageSize, ct));

    [HttpPost("programs")]
    public async Task<ActionResult<LoyaltyProgramDto>> CreateProgram([FromBody] SaveLoyaltyProgramRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateProgramAsync(request, ct));

    [HttpPut("programs/{id:int}")]
    public async Task<ActionResult<LoyaltyProgramDto>> UpdateProgram(int id, [FromBody] SaveLoyaltyProgramRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateProgramAsync(id, request, ct));

    [HttpPost("programs/{id:int}/review")]
    public async Task<ActionResult<LoyaltyProgramDto>> ReviewProgram(int id, [FromBody] ReviewProposalRequestDto request, CancellationToken ct)
        => Ok(await _service.ReviewProgramAsync(id, request, ct));

    [HttpDelete("programs/{id:int}")]
    public async Task<IActionResult> SoftDeleteProgram(int id, CancellationToken ct)
    {
        await _service.SoftDeleteProgramAsync(id, ct);
        return NoContent();
    }

    [HttpPost("programs/{id:int}/restore")]
    public async Task<IActionResult> RestoreProgram(int id, CancellationToken ct)
    {
        await _service.RestoreProgramAsync(id, ct);
        return NoContent();
    }

    [HttpGet("balances")]
    public async Task<ActionResult<IReadOnlyList<CustomerLoyaltyBalanceDto>>> GetCustomerBalances(
        [FromQuery] int? loyaltyProgramId = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
        => Ok(await _service.GetCustomerBalancesAsync(loyaltyProgramId, search, ct));

    [HttpPost("award")]
    public async Task<IActionResult> Award([FromBody] LoyaltyPointsActionDto request, CancellationToken ct)
        => Ok(new { pointsBalance = await _service.AwardPointsAsync(request, ct) });

    [HttpPost("redeem")]
    public async Task<IActionResult> Redeem([FromBody] LoyaltyPointsActionDto request, CancellationToken ct)
        => Ok(new { pointsBalance = await _service.RedeemPointsAsync(request, ct) });
}
