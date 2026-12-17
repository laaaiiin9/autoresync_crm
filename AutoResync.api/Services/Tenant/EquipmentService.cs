using AutoResync.api.DTOs.Tenant.Equipment;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Equipment;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class EquipmentService : IEquipmentService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public EquipmentService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<EquipmentDto>> GetAllAsync(EquipmentQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.Equipment.IgnoreQueryFilters() : _db.Equipment.AsQueryable();
        q = q.Include(e => e.Branch).AsNoTracking();

        if (query.BranchId.HasValue) q = q.Where(e => e.BranchId == query.BranchId.Value);
        if (query.Status.HasValue) q = q.Where(e => e.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(e => e.Name.ToLower().Contains(term) || e.EquipmentCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(e => e.Name).Skip((page - 1) * size).Take(size)
            .Select(e => Map(e)).ToListAsync(ct);

        return new PagedResult<EquipmentDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<EquipmentDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Equipment.IgnoreQueryFilters().Include(e => e.Branch)
            .AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Equipment", id);
        return Map(entity);
    }

    public async Task<EquipmentDto> CreateAsync(SaveEquipmentRequestDto request, CancellationToken ct = default)
    {
        var code = request.EquipmentCode.Trim().ToUpperInvariant();
        if (await _db.Equipment.IgnoreQueryFilters().AnyAsync(e => e.EquipmentCode == code, ct))
            throw new ConflictException($"Equipment code '{code}' already exists.");

        var entity = new Equipment
        {
            BranchId = request.BranchId,
            EquipmentCode = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            SerialNumber = request.SerialNumber?.Trim(),
            Condition = request.Condition.Trim(),
            Status = request.Status,
            TotalQuantity = request.TotalQuantity,
            AvailableQuantity = request.TotalQuantity,
            CreatedBy = _tenantContext.UserId
        };

        _db.Equipment.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<EquipmentDto> UpdateAsync(int id, SaveEquipmentRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Equipment", id);

        entity.BranchId = request.BranchId;
        entity.Name = request.Name.Trim();
        entity.Category = request.Category.Trim();
        entity.SerialNumber = request.SerialNumber?.Trim();
        entity.Condition = request.Condition.Trim();
        entity.Status = request.Status;
        entity.TotalQuantity = request.TotalQuantity;
        entity.AvailableQuantity = Math.Min(entity.AvailableQuantity, request.TotalQuantity);
        entity.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Equipment", id);

        bool hasActiveRequest = await _db.EquipmentRequests
            .AsNoTracking()
            .AnyAsync(r => !r.IsDeleted
                && (r.Status == EquipmentRequestStatus.Approved
                    || r.Status == EquipmentRequestStatus.CheckedOut
                    || r.Status == EquipmentRequestStatus.ReturnPending)
                && r.Items.Any(i => i.EquipmentId == id), ct);

        if (hasActiveRequest)
            throw new DomainException("Cannot deactivate this equipment while there is an active approved or borrowed tool request.");

        entity.IsDeleted = true;
        entity.Status = EquipmentStatus.Retired;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Equipment.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Equipment", id);

        entity.IsDeleted = false;
        entity.Status = EquipmentStatus.Available;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<EquipmentRequestDto>> GetRequestsAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);

        var q = _db.EquipmentRequests.Include(r => r.RequestedByEmployee).Include(r => r.Items).AsNoTracking();
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.RequestedAt).Skip((page - 1) * size).Take(size)
            .Select(r => new EquipmentRequestDto
            {
                Id = r.Id,
                BranchId = r.BranchId,
                RequestNumber = r.RequestNumber,
                RequestedByEmployeeId = r.RequestedByEmployeeId,
                RequestedByName = $"{r.RequestedByEmployee.FirstName} {r.RequestedByEmployee.LastName}".Trim(),
                RepairJobId = r.RepairJobId,
                Status = r.Status.ToString(),
                Purpose = r.Purpose,
                ReviewRemarks = r.ReviewRemarks,
                RequestedAt = r.RequestedAt,
                TotalItems = r.Items.Sum(i => i.QuantityRequested),
                IsDeleted = r.IsDeleted
            }).ToListAsync(ct);

        return new PagedResult<EquipmentRequestDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<EquipmentRequestDto> CreateRequestAsync(CreateEquipmentRequestDto request, CancellationToken ct = default)
    {
        var equipment = await _db.Equipment.FirstOrDefaultAsync(e => e.Id == request.EquipmentId, ct)
            ?? throw new NotFoundException("Equipment", request.EquipmentId);

        if (equipment.AvailableQuantity < request.Quantity)
            throw new DomainException($"Only {equipment.AvailableQuantity} unit(s) of '{equipment.Name}' are currently available.");

        int requesterEmployeeId = request.RequestedByEmployeeId ?? 0;
        if (requesterEmployeeId <= 0)
        {
            var selfEmp = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == _tenantContext.UserId && !e.IsDeleted, ct)
                ?? throw new DomainException("Your user account is not linked to an employee profile.");
            requesterEmployeeId = selfEmp.Id;
        }

        int branchId = request.BranchId > 0 ? request.BranchId : equipment.BranchId;

        var entity = new EquipmentRequest
        {
            BranchId = branchId,
            RequestedByEmployeeId = requesterEmployeeId,
            RepairJobId = request.RepairJobId,
            RequestNumber = $"EQREQ-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Status = EquipmentRequestStatus.Pending,
            Purpose = request.Purpose?.Trim(),
            CreatedBy = _tenantContext.UserId
        };
        entity.Items.Add(new EquipmentRequestItem
        {
            EquipmentId = request.EquipmentId,
            QuantityRequested = request.Quantity
        });

        _db.EquipmentRequests.Add(entity);
        await _db.SaveChangesAsync(ct);

        return new EquipmentRequestDto
        {
            Id = entity.Id,
            BranchId = entity.BranchId,
            RequestNumber = entity.RequestNumber,
            RequestedByEmployeeId = entity.RequestedByEmployeeId,
            Status = entity.Status.ToString(),
            Purpose = entity.Purpose,
            RequestedAt = entity.RequestedAt,
            TotalItems = request.Quantity
        };
    }

    public async Task ApproveRequestAsync(int requestId, CancellationToken ct = default)
    {
        var req = await _db.EquipmentRequests.Include(r => r.Items).ThenInclude(i => i.Equipment)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new NotFoundException(nameof(EquipmentRequest), requestId);

        if (req.Status != EquipmentRequestStatus.Pending)
            throw new DomainException("Only pending equipment requests can be approved.");

        foreach (var item in req.Items)
        {
            if (item.Equipment.AvailableQuantity < item.QuantityRequested)
                throw new DomainException($"Insufficient available quantity for '{item.Equipment.Name}'.");

            item.Equipment.AvailableQuantity -= item.QuantityRequested;
            if (item.Equipment.AvailableQuantity == 0)
                item.Equipment.Status = EquipmentStatus.InUse;

            _db.EquipmentTransactions.Add(new EquipmentTransaction
            {
                EquipmentId = item.EquipmentId,
                EquipmentRequestId = req.Id,
                EmployeeId = req.RequestedByEmployeeId,
                TransactionType = "Borrowed",
                Quantity = item.QuantityRequested
            });
        }

        req.Status = EquipmentRequestStatus.CheckedOut;
        req.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SubmitReturnAsync(int requestId, CancellationToken ct = default)
    {
        var req = await _db.EquipmentRequests
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new NotFoundException(nameof(EquipmentRequest), requestId);

        if (req.Status != EquipmentRequestStatus.CheckedOut)
            throw new DomainException("Only checked-out equipment requests can be submitted for return inspection.");

        req.Status = EquipmentRequestStatus.ReturnPending;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReturnRequestAsync(int requestId, VerifyEquipmentReturnDto? request = null, CancellationToken ct = default)
    {
        var req = await _db.EquipmentRequests.Include(r => r.Items).ThenInclude(i => i.Equipment)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new NotFoundException(nameof(EquipmentRequest), requestId);

        if (req.Status != EquipmentRequestStatus.ReturnPending && req.Status != EquipmentRequestStatus.CheckedOut)
            throw new DomainException("Only return-pending or checked-out equipment requests can be verified as returned.");

        string condition = string.IsNullOrWhiteSpace(request?.Condition) ? "Good" : request!.Condition.Trim();
        string remarks = (request?.Remarks ?? string.Empty).Trim();
        bool isGood = string.Equals(condition, "Good", StringComparison.OrdinalIgnoreCase);

        if (!isGood && string.IsNullOrWhiteSpace(remarks))
            throw new DomainException("Please provide a reason/remarks when a returned tool is damaged or needs maintenance.");

        foreach (var item in req.Items)
        {
            item.QuantityReturned = item.QuantityRequested;
            if (isGood)
            {
                item.Equipment.AvailableQuantity = Math.Min(item.Equipment.TotalQuantity, item.Equipment.AvailableQuantity + item.QuantityRequested);
                if (item.Equipment.AvailableQuantity > 0 && item.Equipment.Status == EquipmentStatus.InUse)
                    item.Equipment.Status = EquipmentStatus.Available;
            }
            else
            {
                item.Equipment.Condition = condition;
                item.Equipment.Status = condition.IndexOf("Damaged", StringComparison.OrdinalIgnoreCase) >= 0
                    ? EquipmentStatus.Damaged
                    : EquipmentStatus.UnderMaintenance;
            }

            _db.EquipmentTransactions.Add(new EquipmentTransaction
            {
                EquipmentId = item.EquipmentId,
                EquipmentRequestId = req.Id,
                EmployeeId = req.RequestedByEmployeeId,
                TransactionType = isGood ? "Returned" : "MaintenanceOut",
                Quantity = item.QuantityRequested,
                ConditionNotes = string.IsNullOrWhiteSpace(remarks) ? condition : $"{condition}: {remarks}"
            });
        }

        req.Status = EquipmentRequestStatus.Returned;
        req.ReviewedAt = DateTime.UtcNow;
        req.ReviewRemarks = string.IsNullOrWhiteSpace(remarks) ? $"Verified ({condition})" : $"{condition}: {remarks}";
        await _db.SaveChangesAsync(ct);
    }

    private static EquipmentDto Map(Equipment e) => new()
    {
        Id = e.Id,
        BranchId = e.BranchId,
        BranchName = e.Branch?.Name ?? string.Empty,
        EquipmentCode = e.EquipmentCode,
        Name = e.Name,
        Category = e.Category,
        SerialNumber = e.SerialNumber,
        Condition = e.Condition,
        Status = e.Status.ToString(),
        TotalQuantity = e.TotalQuantity,
        AvailableQuantity = e.AvailableQuantity,
        IsDeleted = e.IsDeleted
    };
}
