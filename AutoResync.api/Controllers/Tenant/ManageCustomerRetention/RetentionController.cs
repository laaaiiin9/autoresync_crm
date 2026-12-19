using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.DTOs.Tenant.Retention;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Loyalty;

[ApiController]
[Route("api/retention")]
[Authorize]
[HasPermission(Permissions.LoyaltyManage)]
public sealed class RetentionController : ControllerBase
{
    private readonly IRetentionService _service;
    public RetentionController(IRetentionService service) => _service = service;

    // --- Live BI Snapshot for Retention ---

    [HttpGet("bi-snapshot")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<RetentionBiSnapshotDto>> GetBiSnapshot(CancellationToken ct)
        => Ok(await _service.GetBiSnapshotAsync(ct));

    // --- Discounts & Promotions ---

    [HttpGet("discounts")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<PagedResult<DiscountPromotionDto>>> GetDiscounts(
        [FromQuery] string? search = null,
        [FromQuery] string? discountType = null,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetDiscountsAsync(search, discountType, includeArchived, pageNumber, pageSize, ct));

    [HttpPost("discounts")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<DiscountPromotionDto>> CreateDiscount([FromBody] SaveDiscountPromotionRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateDiscountAsync(request, ct));

    [HttpPut("discounts/{id:int}")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<DiscountPromotionDto>> UpdateDiscount(int id, [FromBody] SaveDiscountPromotionRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateDiscountAsync(id, request, ct));

    [HttpPost("discounts/{id:int}/review")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<DiscountPromotionDto>> ReviewDiscount(int id, [FromBody] ReviewProposalRequestDto request, CancellationToken ct)
        => Ok(await _service.ReviewDiscountAsync(id, request, ct));

    [HttpDelete("discounts/{id:int}")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<IActionResult> SoftDeleteDiscount(int id, CancellationToken ct)
    {
        await _service.SoftDeleteDiscountAsync(id, ct);
        return NoContent();
    }

    [HttpPost("discounts/{id:int}/restore")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<IActionResult> RestoreDiscount(int id, CancellationToken ct)
    {
        await _service.RestoreDiscountAsync(id, ct);
        return NoContent();
    }

    [HttpGet("discounts/eligible-for-job/{repairJobId:int}")]
    public async Task<ActionResult<JobDiscountEligibilityResponseDto>> GetEligibleForJob(int repairJobId, CancellationToken ct)
        => Ok(await _service.GetEligibleDiscountsForJobAsync(repairJobId, ct));

    [HttpPost("discounts/{id:int}/apply")]
    public async Task<ActionResult<ApplyDiscountResponseDto>> ApplyDiscount(int id, [FromBody] ApplyDiscountRequestDto request, CancellationToken ct)
        => Ok(await _service.ApplyDiscountToRepairJobAsync(id, request, ct));

    [HttpPost("discounts/{id:int}/notify-eligible")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<EmailCampaignResultDto>> NotifyEligibleForDiscount(int id, CancellationToken ct)
        => Ok(await _service.NotifyEligibleCustomersForDiscountAsync(id, ct));

    [HttpPost("win-back-notify")]
    [HasPermission(Permissions.LoyaltyManage)]
    public async Task<ActionResult<EmailCampaignResultDto>> SendWinBackEmails(CancellationToken ct)
        => Ok(await _service.SendWinBackEmailsAsync(ct));

    // --- BI-Based Retention Documentation ---

    [HttpGet("docs")]
    public async Task<ActionResult<PagedResult<RetentionStrategyDocDto>>> GetDocs(
        [FromQuery] string? search = null,
        [FromQuery] string? strategyType = null,
        [FromQuery] string? status = null,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetDocsAsync(search, strategyType, status, includeArchived, pageNumber, pageSize, ct));

    [HttpPost("docs")]
    public async Task<ActionResult<RetentionStrategyDocDto>> CreateDoc([FromBody] SaveRetentionStrategyDocRequestDto request, CancellationToken ct)
        => Ok(await _service.CreateDocAsync(request, ct));

    [HttpPut("docs/{id:int}")]
    public async Task<ActionResult<RetentionStrategyDocDto>> UpdateDoc(int id, [FromBody] SaveRetentionStrategyDocRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateDocAsync(id, request, ct));

    [HttpDelete("docs/{id:int}")]
    public async Task<IActionResult> SoftDeleteDoc(int id, CancellationToken ct)
    {
        await _service.SoftDeleteDocAsync(id, ct);
        return NoContent();
    }

    [HttpPost("docs/{id:int}/restore")]
    public async Task<IActionResult> RestoreDoc(int id, CancellationToken ct)
    {
        await _service.RestoreDocAsync(id, ct);
        return NoContent();
    }

    // --- Retention Audit Log ---

    [HttpGet("logs")]
    public async Task<ActionResult<PagedResult<RetentionLogEntryDto>>> GetLogs(
        [FromQuery] string? search = null,
        [FromQuery] string? actionFilter = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
        => Ok(await _service.GetLogsAsync(search, actionFilter, pageNumber, pageSize, ct));

    [HttpPost("logs")]
    public async Task<ActionResult<RetentionLogEntryDto>> AddLogNote([FromBody] CreateRetentionLogNoteRequestDto request, CancellationToken ct)
        => Ok(await _service.AddLogNoteAsync(request, ct));
}
