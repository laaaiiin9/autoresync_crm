using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Payments;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Payments;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;
    public PaymentsController(IPaymentService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.PaymentsView)]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetAll([FromQuery] PaymentQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("history")]
    [HasPermission(Permissions.PaymentsView)]
    public async Task<ActionResult<PagedResult<SalesHistoryItemDto>>> GetSalesHistory(
        [FromQuery] string? search = null,
        [FromQuery] int? branchId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await _service.GetSalesHistoryAsync(search, branchId, pageNumber, pageSize, ct));

    [HttpPost]
    [HasPermission(Permissions.PaymentsCreate)]
    public async Task<ActionResult<PaymentDto>> Record([FromBody] RecordPaymentRequestDto request, CancellationToken ct)
        => Ok(await _service.RecordPaymentAsync(request, ct));

    [HttpPost("{id:int}/void")]
    [HasPermission(Permissions.PaymentsVoidOrRefund)]
    public async Task<IActionResult> Void(int id, [FromBody] VoidOrRefundPaymentRequestDto request, CancellationToken ct)
    {
        await _service.VoidPaymentAsync(id, request.Reason, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/refund")]
    [HasPermission(Permissions.PaymentsVoidOrRefund)]
    public async Task<IActionResult> Refund(int id, [FromBody] VoidOrRefundPaymentRequestDto request, CancellationToken ct)
    {
        await _service.RefundPaymentAsync(id, request.Reason, ct);
        return NoContent();
    }
}
