using AutoResync.api.Authorization;
using AutoResync.api.DTOs.Tenant.Notifications;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Tenant.Notifications;

[ApiController]
[Route("api/notifications")]
[HasPermission(Permissions.NotificationsView)]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;
    public NotificationsController(INotificationService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _service.GetAllAsync(pageNumber, pageSize, ct));

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken ct)
    {
        await _service.MarkAsReadAsync(id, ct);
        return NoContent();
    }
}
