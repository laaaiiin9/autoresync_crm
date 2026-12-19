using AutoResync.api.DTOs.Tenant.Branches;
using AutoResync.api.Helpers;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class BranchService : IBranchService
{
    private readonly TenantDbContext _db;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _tenantContext;

    public BranchService(TenantDbContext db, PlatformDbContext platformDb, ITenantContext tenantContext)
    {
        _db = db;
        _platformDb = platformDb;
        _tenantContext = tenantContext;
    }

    public async Task<BranchPlanLimitDto> GetPlanLimitAsync(CancellationToken ct = default)
    {
        var activeCount = await _db.Branches.CountAsync(b => !b.IsDeleted && b.IsActive, ct);
        string planName = "Standard";
        int maxBranches = 1;

        if (_tenantContext.TenantId.HasValue)
        {
            var latestSub = await _platformDb.Subscriptions
                .Include(s => s.SubscriptionPlan)
                .AsNoTracking()
                .Where(s => s.TenantId == _tenantContext.TenantId.Value && !s.IsDeleted)
                .OrderByDescending(s => s.Status == SubscriptionStatus.Active)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync(ct);

            if (latestSub?.SubscriptionPlan != null)
            {
                planName = latestSub.SubscriptionPlan.Name;
                maxBranches = Math.Max(1, latestSub.SubscriptionPlan.MaxBranches);
            }
        }

        return new BranchPlanLimitDto
        {
            PlanName = planName,
            CurrentActiveBranches = activeCount,
            MaxBranches = maxBranches
        };
    }

    public async Task<PagedResult<BranchDto>> GetAllAsync(BranchQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.Branches.IgnoreQueryFilters() : _db.Branches.AsQueryable();
        q = q.AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
        {
            q = q.Where(b => _tenantContext.AuthorizedBranchIds.Contains(b.Id));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(b => b.Name.ToLower().Contains(term) || b.Code.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(b => b.IsActive == query.IsActive.Value);
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(b => b.Name).Skip((page - 1) * size).Take(size)
            .Select(b => Map(b)).ToListAsync(ct);

        return new PagedResult<BranchDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<BranchDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Branches.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException(nameof(Branch), id);
        return Map(entity);
    }

    public async Task<BranchDto> CreateAsync(SaveBranchRequestDto request, CancellationToken ct = default)
    {
        var limit = await GetPlanLimitAsync(ct);
        if (!limit.CanAddMore)
        {
            throw new DomainException(
                $"Branch limit reached ({limit.CurrentActiveBranches}/{limit.MaxBranches}) for your {limit.PlanName} plan. Upgrade your subscription plan to add more branches.");
        }

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? $"BR-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(100, 999)}"
            : request.Code.Trim().ToUpperInvariant();

        if (await _db.Branches.IgnoreQueryFilters().AnyAsync(b => b.Code == code, ct))
        {
            code = $"BR-{Random.Shared.Next(10000, 99999)}";
        }

        var entity = new Branch
        {
            Name = request.Name.Trim(),
            Code = code,
            Address = request.Address.Trim(),
            ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber),
            Email = request.Email?.Trim(),
            IsActive = request.IsActive,
            CreatedBy = _tenantContext.UserId
        };

        _db.Branches.Add(entity);
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Branch.Created", entity.Id, $"Created branch '{entity.Name}'.", ct);
        return Map(entity);
    }

    public async Task<BranchDto> UpdateAsync(int id, SaveBranchRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException(nameof(Branch), id);

        entity.Name = request.Name.Trim();
        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            var code = request.Code.Trim().ToUpperInvariant();
            if (!await _db.Branches.IgnoreQueryFilters().AnyAsync(b => b.Id != id && b.Code == code, ct))
            {
                entity.Code = code;
            }
        }
        entity.Address = request.Address.Trim();
        entity.ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber);
        entity.Email = request.Email?.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        await AuditAsync("Branch.Updated", entity.Id, $"Updated branch '{entity.Name}'.", ct);
        return Map(entity);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException(nameof(Branch), id);

        var activeBranchCount = await _db.Branches.CountAsync(b => !b.IsDeleted && b.IsActive, ct);
        var limit = await GetPlanLimitAsync(ct);
        if (limit.MaxBranches <= 1 || activeBranchCount <= 1)
        {
            throw new DomainException("Cannot deactivate your only active branch. Every company must keep at least one active branch.");
        }

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Branch.SoftDeleted", entity.Id, $"Archived branch '{entity.Name}'.", ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Branches.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException(nameof(Branch), id);

        entity.IsDeleted = false;
        entity.IsActive = true;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Branch.Restored", entity.Id, $"Restored branch '{entity.Name}'.", ct);
    }

    private async Task AuditAsync(string action, int id, string details, CancellationToken ct)
    {
        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = id,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = action,
            EntityName = nameof(Branch),
            EntityId = id.ToString(),
            Details = details
        });
        await _db.SaveChangesAsync(ct);
    }

    private static BranchDto Map(Branch b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Code = b.Code,
        Address = b.Address,
        ContactNumber = b.ContactNumber,
        Email = b.Email,
        IsActive = b.IsActive,
        IsDeleted = b.IsDeleted,
        CreatedAt = b.CreatedAt
    };
}
