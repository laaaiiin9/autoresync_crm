using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Customers;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Customers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerService _service;
    public CustomersController(ICustomerService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.CustomersView)]
    public async Task<ActionResult<PagedResult<CustomerDto>>> GetAll([FromQuery] CustomerQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.CustomersView)]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    [HasPermission(Permissions.CustomersCreate)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] SaveCustomerRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.CustomersUpdate)]
    public async Task<ActionResult<CustomerDto>> Update(int id, [FromBody] SaveCustomerRequestDto request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.CustomersSoftDelete)]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
    {
        await _service.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    [HasPermission(Permissions.CustomersRestore)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await _service.RestoreAsync(id, ct);
        return NoContent();
    }
}
