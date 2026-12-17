using AutoResync.api.DTOs.Tenant.Vehicles;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Vehicles;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class VehicleService : IVehicleService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public VehicleService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<VehicleDto>> GetAllAsync(VehicleQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.Vehicles.IgnoreQueryFilters() : _db.Vehicles.AsQueryable();
        q = q.Include(v => v.Customer).AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(v => _tenantContext.AuthorizedBranchIds.Contains(v.Customer.BranchId));
        if (query.BranchId.HasValue) q = q.Where(v => v.Customer.BranchId == query.BranchId.Value);
        if (query.CustomerId.HasValue) q = q.Where(v => v.CustomerId == query.CustomerId.Value);
        if (!string.IsNullOrWhiteSpace(query.VehicleType)) q = q.Where(v => v.VehicleType == query.VehicleType);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(v =>
                v.PlateNumber.ToLower().Contains(term) ||
                v.Make.ToLower().Contains(term) ||
                v.Model.ToLower().Contains(term) ||
                v.Customer.FirstName.ToLower().Contains(term) ||
                v.Customer.LastName.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(v => v.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(v => Map(v)).ToListAsync(ct);

        return new PagedResult<VehicleDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<VehicleDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Vehicles.IgnoreQueryFilters().Include(v => v.Customer)
            .AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new NotFoundException(nameof(Vehicle), id);
        return Map(entity);
    }

    public async Task<VehicleDto> CreateAsync(SaveVehicleRequestDto request, CancellationToken ct = default)
    {
        var plate = request.PlateNumber.Trim().ToUpperInvariant();
        if (await _db.Vehicles.IgnoreQueryFilters().AnyAsync(v => v.PlateNumber == plate, ct))
        {
            throw new ConflictException($"Vehicle with plate number '{plate}' already exists.");
        }

        var entity = new Vehicle
        {
            CustomerId = request.CustomerId,
            PlateNumber = plate,
            Make = request.Make.Trim(),
            Model = request.Model.Trim(),
            Year = request.Year,
            VehicleType = request.VehicleType.Trim(),
            Color = request.Color?.Trim(),
            Vin = request.Vin?.Trim(),
            Mileage = request.Mileage,
            IsActive = request.IsActive,
            CreatedBy = _tenantContext.UserId
        };

        _db.Vehicles.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<VehicleDto> UpdateAsync(int id, SaveVehicleRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new NotFoundException(nameof(Vehicle), id);

        var plate = request.PlateNumber.Trim().ToUpperInvariant();
        if (await _db.Vehicles.IgnoreQueryFilters().AnyAsync(v => v.Id != id && v.PlateNumber == plate, ct))
        {
            throw new ConflictException($"Vehicle with plate number '{plate}' already exists.");
        }

        entity.CustomerId = request.CustomerId;
        entity.PlateNumber = plate;
        entity.Make = request.Make.Trim();
        entity.Model = request.Model.Trim();
        entity.Year = request.Year;
        entity.VehicleType = request.VehicleType.Trim();
        entity.Color = request.Color?.Trim();
        entity.Vin = request.Vin?.Trim();
        entity.Mileage = request.Mileage;
        entity.IsActive = request.IsActive;
        entity.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new NotFoundException(nameof(Vehicle), id);

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Vehicles.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new NotFoundException(nameof(Vehicle), id);

        entity.IsDeleted = false;
        entity.IsActive = true;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    private static VehicleDto Map(Vehicle v) => new()
    {
        Id = v.Id,
        CustomerId = v.CustomerId,
        CustomerName = v.Customer != null ? $"{v.Customer.FirstName} {v.Customer.LastName}".Trim() : string.Empty,
        PlateNumber = v.PlateNumber,
        Make = v.Make,
        Model = v.Model,
        Year = v.Year,
        VehicleType = v.VehicleType,
        Color = v.Color,
        Vin = v.Vin,
        Mileage = v.Mileage,
        IsActive = v.IsActive,
        IsDeleted = v.IsDeleted
    };
}
