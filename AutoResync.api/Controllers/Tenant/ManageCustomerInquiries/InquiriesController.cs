using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Inquiries;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AutoResync.api.Controllers.Tenant.Inquiries;

[ApiController]
[Route("api/inquiries")]
public sealed class InquiriesController : ControllerBase
{
    private readonly IInquiryService _service;
    public InquiriesController(IInquiryService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.InquiriesView)]
    public async Task<ActionResult<PagedResult<InquiryDto>>> GetAll([FromQuery] InquiryQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.InquiriesView)]
    public async Task<ActionResult<InquiryDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.InquiriesCreate)]
    public async Task<ActionResult<InquiryDto>> Create([FromBody] SaveInquiryRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.InquiriesUpdate)]
    public async Task<ActionResult<InquiryDto>> Update(int id, [FromBody] SaveInquiryRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.InquiriesSoftDelete)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.InquiriesSoftDelete)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/follow-up")]
    [HasPermission(Permissions.InquiriesUpdate)]
    public async Task<ActionResult<InquiryDto>> LogFollowUp(
        int id,
        [FromBody] LogInquiryFollowUpRequestDto request,
        CancellationToken ct)
        => Ok(await _service.LogFollowUpAsync(id, request, ct));

    [HttpPost("{id:int}/convert-to-customer")]
    [HasPermission(Permissions.CustomersCreate)]
    public async Task<ActionResult<ConvertInquiryToCustomerResponseDto>> ConvertToCustomer(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ConvertInquiryToCustomerRequestDto? request,
        CancellationToken ct)
    {
        var result = await _service.ConvertToCustomerAsync(
            id,
            request ?? new ConvertInquiryToCustomerRequestDto(),
            ct);
        return Ok(result);
    }
}
