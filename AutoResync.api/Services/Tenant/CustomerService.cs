using AutoResync.api.DTOs.Tenant.Customers;
using AutoResync.api.Helpers;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class CustomerService : ICustomerService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CustomerService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<CustomerDto>> GetAllAsync(CustomerQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.Customers.IgnoreQueryFilters() : _db.Customers.AsQueryable();
        q = q.Include(c => c.Branch).Include(c => c.Vehicles).AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
        {
            q = q.Where(c => _tenantContext.AuthorizedBranchIds.Contains(c.BranchId));
        }

        if (query.BranchId.HasValue) q = q.Where(c => c.BranchId == query.BranchId.Value);
        if (query.IsActive.HasValue) q = q.Where(c => c.IsActive == query.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(c =>
                c.FirstName.ToLower().Contains(term) ||
                c.LastName.ToLower().Contains(term) ||
                (c.Email != null && c.Email.ToLower().Contains(term)) ||
                c.ContactNumber.ToLower().Contains(term) ||
                c.CustomerCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(c => c.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var customerIds = rows.Select(c => c.Id).ToList();

        var pointsLookup = await _db.CustomerLoyaltyAccounts.AsNoTracking()
            .Where(a => customerIds.Contains(a.CustomerId))
            .GroupBy(a => a.CustomerId)
            .Select(g => new { CustomerId = g.Key, Points = g.Sum(x => x.PointsBalance) })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Points, ct);

        var visitsLookup = await _db.RepairJobs.AsNoTracking()
            .Where(j => customerIds.Contains(j.CustomerId) && j.Status != AutoResync.domain.Enums.RepairJobStatus.Cancelled)
            .GroupBy(j => j.CustomerId)
            .Select(g => new { CustomerId = g.Key, Visits = g.Count() })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Visits, ct);

        var items = rows.Select(c => Map(
            c,
            pointsLookup.TryGetValue(c.Id, out var pts) ? pts : 0,
            visitsLookup.TryGetValue(c.Id, out var v) ? v : 0)).ToList();

        return new PagedResult<CustomerDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Customers.IgnoreQueryFilters()
            .Include(c => c.Branch).Include(c => c.Vehicles)
            .AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Customer), id);
        var pts = await _db.CustomerLoyaltyAccounts.AsNoTracking()
            .Where(a => a.CustomerId == id)
            .SumAsync(a => (int?)a.PointsBalance, ct) ?? 0;
        var visits = await _db.RepairJobs.AsNoTracking()
            .CountAsync(j => j.CustomerId == id && j.Status != AutoResync.domain.Enums.RepairJobStatus.Cancelled, ct);
        return Map(entity, pts, visits);
    }

    public async Task<CustomerDto> CreateAsync(SaveCustomerRequestDto request, CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(request.CustomerCode)
            ? $"CUST-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(100, 999)}"
            : request.CustomerCode.Trim().ToUpperInvariant();

        if (await _db.Customers.IgnoreQueryFilters().AnyAsync(c => c.CustomerCode == code, ct))
        {
            code = $"CUST-{Random.Shared.Next(10000, 99999)}";
        }

        var entity = new Customer
        {
            BranchId = request.BranchId,
            CustomerCode = code,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email?.Trim(),
            ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber),
            Address = request.Address?.Trim(),
            IsActive = request.IsActive,
            CreatedBy = _tenantContext.UserId
        };

        _db.Customers.Add(entity);
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Customer.Created", entity.BranchId, entity.Id, $"Created customer '{entity.FirstName} {entity.LastName}'.", ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Customer), id);

        entity.BranchId = request.BranchId;
        entity.FirstName = request.FirstName.Trim();
        entity.LastName = request.LastName.Trim();
        entity.Email = request.Email?.Trim();
        entity.ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber);
        entity.Address = request.Address?.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        await AuditAsync("Customer.Updated", entity.BranchId, entity.Id, $"Updated customer '{entity.FirstName} {entity.LastName}'.", ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Customer), id);

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Customer.SoftDeleted", entity.BranchId, entity.Id, $"Archived customer '{entity.FirstName} {entity.LastName}'.", ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Customers.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Customer), id);

        entity.IsDeleted = false;
        entity.IsActive = true;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
        await AuditAsync("Customer.Restored", entity.BranchId, entity.Id, $"Restored customer '{entity.FirstName} {entity.LastName}'.", ct);
    }

    private async Task AuditAsync(string action, int branchId, int id, string details, CancellationToken ct)
    {
        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = branchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = action,
            EntityName = nameof(Customer),
            EntityId = id.ToString(),
            Details = details
        });
        await _db.SaveChangesAsync(ct);
    }

    private static CustomerDto Map(Customer c, int loyaltyPoints = 0, int totalVisits = 0) => new()
    {
        Id = c.Id,
        BranchId = c.BranchId,
        BranchName = c.Branch?.Name ?? string.Empty,
        CustomerCode = c.CustomerCode,
        FirstName = c.FirstName,
        LastName = c.LastName,
        Email = c.Email,
        ContactNumber = c.ContactNumber,
        Address = c.Address,
        IsActive = c.IsActive,
        IsDeleted = c.IsDeleted,
        VehicleCount = c.Vehicles?.Count ?? 0,
        LoyaltyPoints = loyaltyPoints,
        TotalVisits = totalVisits,
        CreatedAt = c.CreatedAt
    };
}
