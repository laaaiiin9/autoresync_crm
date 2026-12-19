using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Employees;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Employees;

[ApiController]
[Route("api/employees")]
[HasPermission(Permissions.UsersManage)]
public sealed class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;
    public EmployeesController(IEmployeeService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetAll([FromQuery] EmployeeQueryDto query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] CreateEmployeeRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> Update(int id, [FromBody] UpdateEmployeeRequestDto request, CancellationToken ct)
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

    [HttpGet("{id:int}/account-info")]
    public async Task<ActionResult<EmployeeAccountInfoDto>> GetAccountInfo(int id, CancellationToken ct)
        => Ok(await _service.GetAccountInfoAsync(id, ct));

    [HttpPost("{id:int}/recover-account")]
    public async Task<ActionResult<EmployeeAccountInfoDto>> RecoverAccount(
        int id,
        [FromBody] RecoverEmployeeAccountRequestDto request,
        CancellationToken ct)
        => Ok(await _service.RecoverAccountAsync(id, request, ct));
}
