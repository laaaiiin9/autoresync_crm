using AutoResync.domain.Common;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Controllers.Tenant.AuditLogs;

public sealed class TenantAuditLogItemDto
{
    public int Id { get; set; }
    public int? BranchId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime OccurredAt { get; set; }
}

[ApiController]
[Route("api/audit-logs")]
[Authorize]
public sealed class TenantAuditLogsController : ControllerBase
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;

    public TenantAuditLogsController(TenantDbContext db, ITenantContext ctx)
    {
        _db = db;
        _ctx = ctx;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TenantAuditLogItemDto>>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        if (!_ctx.UserId.HasValue)
            return Forbid();

        bool isOwnerOrManager = await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _ctx.UserId.Value &&
                (ur.Role.Name == SystemRoles.Owner || ur.Role.Name == SystemRoles.Manager), ct);
        if (!isOwnerOrManager)
            return Forbid();

        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);

        var q = _db.TenantAuditLogs.AsNoTracking().AsQueryable();
        if (_ctx.AuthorizedBranchIds.Count > 0)
        {
            q = q.Where(a => !a.BranchId.HasValue || _ctx.AuthorizedBranchIds.Contains(a.BranchId.Value));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(a =>
                a.Action.ToLower().Contains(term) ||
                a.EntityName.ToLower().Contains(term) ||
                (a.ActorEmail != null && a.ActorEmail.ToLower().Contains(term)) ||
                (a.Details != null && a.Details.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(a => new TenantAuditLogItemDto
            {
                Id = a.Id,
                BranchId = a.BranchId,
                ActorEmail = a.ActorEmail ?? "System",
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Details = a.Details,
                OccurredAt = a.OccurredAt
            })
            .ToListAsync(ct);

        return Ok(new PagedResult<TenantAuditLogItemDto>
        {
            Items = items,
            TotalCount = total,
            PageNumber = page,
            PageSize = size
        });
    }
}
