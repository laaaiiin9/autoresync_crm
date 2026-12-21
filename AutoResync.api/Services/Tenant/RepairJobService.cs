using AutoResync.api.DTOs.Tenant.RepairJobs;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using RepairJobServiceEntity = AutoResync.domain.Entities.Tenant.RepairJobs.RepairJobService;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class RepairJobService : IRepairJobService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public RepairJobService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<RepairJobDto>> GetAllAsync(RepairJobQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.RepairJobs.IgnoreQueryFilters() : _db.RepairJobs.AsQueryable();
        q = q.Include(r => r.Branch)
             .Include(r => r.Customer)
             .Include(r => r.Vehicle)
             .Include(r => r.Services.Where(s => !s.IsDeleted))
             .Include(r => r.Assignments.Where(a => a.IsCurrent)).ThenInclude(a => a.MechanicEmployee)
             .AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(r => _tenantContext.AuthorizedBranchIds.Contains(r.BranchId));
        if (query.BranchId.HasValue) q = q.Where(r => r.BranchId == query.BranchId.Value);
        if (query.Status.HasValue) q = q.Where(r => r.Status == query.Status.Value);

        // Mechanic-only users can only view Repair Jobs currently assigned to them
        bool isMechanicOnly = _tenantContext.UserId.HasValue
            && await _db.UserRoles.AsNoTracking().AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value && ur.Role.Name == SystemRoles.Mechanic, ct)
            && !await _db.UserRoles.AsNoTracking().AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value &&
                (ur.Role.Name == SystemRoles.Owner || ur.Role.Name == SystemRoles.Manager || ur.Role.Name == SystemRoles.Receptionist), ct);

        if (isMechanicOnly)
        {
            var selfEmpId = await _db.Employees.AsNoTracking()
                .Where(e => e.UserId == _tenantContext.UserId!.Value && !e.IsDeleted)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync(ct);

            if (selfEmpId.HasValue)
                q = q.Where(r => r.Assignments.Any(a => a.IsCurrent && a.MechanicEmployeeId == selfEmpId.Value));
            else
                q = q.Where(r => false);
        }
        else if (query.MechanicEmployeeId.HasValue)
        {
            q = q.Where(r => r.Assignments.Any(a => a.IsCurrent && a.MechanicEmployeeId == query.MechanicEmployeeId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(r =>
                r.JobNumber.ToLower().Contains(term) ||
                r.Customer.FirstName.ToLower().Contains(term) ||
                r.Customer.LastName.ToLower().Contains(term) ||
                r.Vehicle.PlateNumber.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(r => r.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);

        var mechanicIds = rows
            .Select(r => r.Assignments.FirstOrDefault(a => a.IsCurrent)?.MechanicEmployeeId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var perfLookup = await BuildMechanicPerformanceLookupAsync(mechanicIds, ct);
        var jobIds = rows.Select(r => r.Id).ToList();
        var latestRemarksLookup = await _db.RepairStatusHistory.AsNoTracking()
            .Where(h => jobIds.Contains(h.RepairJobId) && h.Remarks != null && h.Remarks != "")
            .OrderByDescending(h => h.CreatedAt)
            .ThenByDescending(h => h.Id)
            .GroupBy(h => h.RepairJobId)
            .Select(g => new { JobId = g.Key, Remarks = g.First().Remarks })
            .ToDictionaryAsync(x => x.JobId, x => x.Remarks, ct);

        var items = rows.Select(r =>
        {
            var mechId = r.Assignments.FirstOrDefault(a => a.IsCurrent)?.MechanicEmployeeId;
            var perf = mechId.HasValue && perfLookup.TryGetValue(mechId.Value, out var p) ? p.Indicator : "-";
            latestRemarksLookup.TryGetValue(r.Id, out var remarks);
            return Map(r, perf, remarks);
        }).ToList();

        return new PagedResult<RepairJobDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<RepairJobDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.RepairJobs.IgnoreQueryFilters()
            .Include(r => r.Branch).Include(r => r.Customer).Include(r => r.Vehicle)
            .Include(r => r.Services.Where(s => !s.IsDeleted))
            .Include(r => r.Assignments.Where(a => a.IsCurrent)).ThenInclude(a => a.MechanicEmployee)
            .AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        var mechId = entity.Assignments.FirstOrDefault(a => a.IsCurrent)?.MechanicEmployeeId;
        var perf = "-";
        if (mechId.HasValue)
        {
            var lookup = await BuildMechanicPerformanceLookupAsync(new List<int> { mechId.Value }, ct);
            if (lookup.TryGetValue(mechId.Value, out var p)) perf = p.Indicator;
        }
        var latestRemarks = await _db.RepairStatusHistory.AsNoTracking()
            .Where(h => h.RepairJobId == entity.Id && h.Remarks != null && h.Remarks != "")
            .OrderByDescending(h => h.CreatedAt)
            .ThenByDescending(h => h.Id)
            .Select(h => h.Remarks)
            .FirstOrDefaultAsync(ct);

        return Map(entity, perf, latestRemarks);
    }

    public async Task<RepairJobDto> CreateAsync(CreateRepairJobRequestDto request, CancellationToken ct = default)
    {
        var jobNumber = $"RJ-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var initialStatus = request.MechanicEmployeeId.HasValue ? RepairJobStatus.Assigned : RepairJobStatus.Pending;

        var job = new RepairJob
        {
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            VehicleId = request.VehicleId,
            JobNumber = jobNumber,
            ReportedIssue = request.ReportedIssue.Trim(),
            InspectionNotes = request.InspectionNotes?.Trim(),
            Status = initialStatus,
            EstimatedCost = request.EstimatedCost,
            TotalCost = request.EstimatedCost,
            CreatedBy = _tenantContext.UserId
        };

        _db.RepairJobs.Add(job);
        await _db.SaveChangesAsync(ct);

        _db.RepairStatusHistory.Add(new RepairStatusHistory
        {
            RepairJobId = job.Id,
            PreviousStatus = RepairJobStatus.Pending,
            NewStatus = initialStatus,
            Remarks = "Repair job created.",
            CreatedBy = _tenantContext.UserId
        });

        if (request.MechanicEmployeeId.HasValue)
        {
            _db.RepairJobAssignments.Add(new RepairJobAssignment
            {
                RepairJobId = job.Id,
                MechanicEmployeeId = request.MechanicEmployeeId.Value,
                IsCurrent = true,
                CreatedBy = _tenantContext.UserId
            });
        }

        _db.Notifications.Add(new Notification
        {
            BranchId = job.BranchId,
            NotificationType = "RepairJobCreated",
            Title = $"New Repair Job {job.JobNumber}",
            Message = $"Repair job {job.JobNumber} created: {job.ReportedIssue}",
            DeliveryStatus = "Delivered"
        });

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(job.Id, ct);
    }

    public async Task<RepairJobDto> UpdateAsync(int id, UpdateRepairJobRequestDto request, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.Include(r => r.Services).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        if (job.Status is RepairJobStatus.Completed or RepairJobStatus.Cancelled)
        {
            throw new DomainException("Completed or cancelled repair jobs cannot be edited.");
        }

        job.ReportedIssue = request.ReportedIssue.Trim();
        job.InspectionNotes = request.InspectionNotes?.Trim();
        job.EstimatedCost = request.EstimatedCost;
        if (!job.Services.Any())
        {
            job.TotalCost = request.EstimatedCost;
        }
        job.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RepairJobDto> AddServiceAsync(int id, AddRepairServiceRequestDto request, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.Include(r => r.Services).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        var lineTotal = request.Quantity * request.UnitPrice;
        job.Services.Add(new RepairJobServiceEntity
        {
            RepairJobId = job.Id,
            ServiceCategory = request.ServiceCategory.Trim(),
            ServiceName = request.ServiceName.Trim(),
            Description = request.Description?.Trim(),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            LineTotal = lineTotal,
            CreatedBy = _tenantContext.UserId
        });

        job.TotalCost = job.Services.Sum(s => s.LineTotal);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RepairJobDto> UpdateStatusAsync(int id, UpdateRepairStatusRequestDto request, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        if (job.Status == RepairJobStatus.Cancelled)
            throw new DomainException("Cancelled repair jobs cannot transition to another status.");
        if (job.Status == RepairJobStatus.Completed && request.NewStatus != RepairJobStatus.Completed)
            throw new DomainException("Completed repair jobs cannot be reopened.");

        bool isMechanicOnly = _tenantContext.UserId.HasValue && await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value && ur.Role.Name == SystemRoles.Mechanic, ct)
            && !await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value &&
                (ur.Role.Name == SystemRoles.Owner || ur.Role.Name == SystemRoles.Manager || ur.Role.Name == SystemRoles.Receptionist), ct);

        if (isMechanicOnly)
        {
            if (request.NewStatus is not (RepairJobStatus.InProgress or RepairJobStatus.OnHold or RepairJobStatus.AwaitingApproval or RepairJobStatus.Completed))
            {
                throw new DomainException("Mechanics can only update status to InProgress, OnHold, AwaitingApproval, or Completed.");
            }
            if ((int)request.NewStatus < (int)job.Status)
            {
                throw new DomainException($"Cannot revert repair job status backward from {job.Status} to {request.NewStatus}.");
            }
        }

        if ((request.NewStatus == RepairJobStatus.AwaitingApproval || request.NewStatus == RepairJobStatus.OnHold)
            && string.IsNullOrWhiteSpace(request.Remarks))
        {
            throw new DomainException($"Remarks are required when setting status to {request.NewStatus} so the receptionist/manager knows the details.");
        }

        var previous = job.Status;
        job.Status = request.NewStatus;
        job.UpdatedBy = _tenantContext.UserId;

        if (request.NewStatus == RepairJobStatus.InProgress && !job.StartedAt.HasValue)
            job.StartedAt = DateTime.UtcNow;
        if (request.NewStatus == RepairJobStatus.Completed)
        {
            job.StartedAt ??= job.CreatedAt;
            job.CompletedAt = DateTime.UtcNow;
        }
        if (request.NewStatus == RepairJobStatus.Cancelled)
        {
            job.CancelledAt = DateTime.UtcNow;
            job.CancellationReason = request.Remarks;
        }

        _db.RepairStatusHistory.Add(new RepairStatusHistory
        {
            RepairJobId = job.Id,
            PreviousStatus = previous,
            NewStatus = request.NewStatus,
            Remarks = request.Remarks,
            CreatedBy = _tenantContext.UserId
        });

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = job.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "RepairJob.StatusChanged",
            EntityName = nameof(RepairJob),
            EntityId = job.Id.ToString(),
            Details = $"Job {job.JobNumber}: {previous} -> {request.NewStatus}"
        });

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RepairJobDto> AssignMechanicAsync(int id, AssignMechanicRequestDto request, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.Include(r => r.Assignments).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        foreach (var current in job.Assignments.Where(a => a.IsCurrent))
        {
            current.IsCurrent = false;
            current.UnassignedAt = DateTime.UtcNow;
        }

        _db.RepairJobAssignments.Add(new RepairJobAssignment
        {
            RepairJobId = job.Id,
            MechanicEmployeeId = request.MechanicEmployeeId,
            IsCurrent = true,
            Notes = request.Notes,
            CreatedBy = _tenantContext.UserId
        });

        if (job.Status == RepairJobStatus.Pending)
        {
            job.Status = RepairJobStatus.Assigned;
            _db.RepairStatusHistory.Add(new RepairStatusHistory
            {
                RepairJobId = job.Id,
                PreviousStatus = RepairJobStatus.Pending,
                NewStatus = RepairJobStatus.Assigned,
                Remarks = "Mechanic assigned.",
                CreatedBy = _tenantContext.UserId
            });
        }

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        job.IsDeleted = true;
        job.DeletedAt = DateTime.UtcNow;
        job.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException(nameof(RepairJob), id);

        job.IsDeleted = false;
        job.DeletedAt = null;
        job.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MechanicWorkloadDto>> GetMechanicWorkloadsAsync(int? branchId, CancellationToken ct = default)
    {
        var mechanicsQuery = _db.Employees.Include(e => e.Branch).AsNoTracking()
            .Where(e => e.IsActive && e.Position.ToLower().Contains("mechanic"));

        if (branchId.HasValue) mechanicsQuery = mechanicsQuery.Where(e => e.BranchId == branchId.Value);

        var mechanics = await mechanicsQuery.ToListAsync(ct);
        var mechanicIds = mechanics.Select(m => m.Id).ToList();
        var assignments = await _db.RepairJobAssignments
            .Include(a => a.RepairJob)
            .AsNoTracking()
            .Where(a => mechanicIds.Contains(a.MechanicEmployeeId))
            .ToListAsync(ct);

        var perfLookup = await BuildMechanicPerformanceLookupAsync(mechanicIds, ct);

        return mechanics.Select(m =>
        {
            perfLookup.TryGetValue(m.Id, out var perf);
            return new MechanicWorkloadDto
            {
                EmployeeId = m.Id,
                FullName = $"{m.FirstName} {m.LastName}".Trim(),
                BranchName = m.Branch?.Name ?? string.Empty,
                Specialization = m.Specialization,
                ActiveAssignedJobs = assignments.Count(a => a.MechanicEmployeeId == m.Id && a.IsCurrent &&
                    a.RepairJob.Status != RepairJobStatus.Completed && a.RepairJob.Status != RepairJobStatus.Cancelled),
                CompletedJobs = assignments.Count(a => a.MechanicEmployeeId == m.Id && a.RepairJob.Status == RepairJobStatus.Completed),
                CompletionRate = perf.CompletionRate,
                AverageRating = perf.AverageRating,
                PerformanceIndicator = perf.Indicator ?? "New"
            };
        }).ToList();
    }

    private async Task<Dictionary<int, (double CompletionRate, double? AverageRating, string Indicator)>> BuildMechanicPerformanceLookupAsync(
        List<int> mechanicIds,
        CancellationToken ct)
    {
        var result = new Dictionary<int, (double, double?, string)>();
        if (mechanicIds.Count == 0) return result;

        var assignments = await _db.RepairJobAssignments
            .Include(a => a.RepairJob)
            .AsNoTracking()
            .Where(a => mechanicIds.Contains(a.MechanicEmployeeId) && a.RepairJob.Status != RepairJobStatus.Cancelled)
            .Select(a => new { a.MechanicEmployeeId, a.RepairJobId, a.RepairJob.Status })
            .ToListAsync(ct);

        var jobIds = assignments.Select(a => a.RepairJobId).Distinct().ToList();
        var ratingsByJob = await _db.CustomerFeedback
            .AsNoTracking()
            .Where(f => f.RepairJobId.HasValue && jobIds.Contains(f.RepairJobId.Value) && f.Rating.HasValue)
            .GroupBy(f => f.RepairJobId!.Value)
            .Select(g => new { JobId = g.Key, AvgRating = g.Average(x => (double)x.Rating!.Value) })
            .ToDictionaryAsync(x => x.JobId, x => x.AvgRating, ct);

        foreach (var mechId in mechanicIds)
        {
            var mechJobs = assignments.Where(a => a.MechanicEmployeeId == mechId).ToList();
            var totalJobs = mechJobs.Count;
            if (totalJobs == 0)
            {
                result[mechId] = (0, null, "New");
                continue;
            }

            var completed = mechJobs.Count(a => a.Status == RepairJobStatus.Completed);
            var rate = Math.Round((double)completed / totalJobs * 100.0, 0);

            var mechRatings = mechJobs
                .Select(a => a.RepairJobId)
                .Distinct()
                .Where(jid => ratingsByJob.ContainsKey(jid))
                .Select(jid => ratingsByJob[jid])
                .ToList();

            double? avgRating = mechRatings.Count > 0 ? Math.Round(mechRatings.Average(), 1) : null;

            string tier;
            if (rate >= 85 && (!avgRating.HasValue || avgRating.Value >= 4.2))
                tier = "Top Performer";
            else if (rate >= 65 && (!avgRating.HasValue || avgRating.Value >= 3.5))
                tier = "Good";
            else if (rate >= 40)
                tier = "Average";
            else
                tier = "Needs Attention";

            var detail = avgRating.HasValue
                ? $"{tier} ({rate:0}% • {avgRating.Value:0.0}★)"
                : $"{tier} ({rate:0}% • {completed}/{totalJobs})";

            result[mechId] = (rate, avgRating, detail);
        }

        return result;
    }

    public async Task<IReadOnlyList<RepairJobServiceItemDto>> GetServicesAsync(int repairJobId, CancellationToken ct = default)
    {
        return await _db.RepairJobServices.AsNoTracking()
            .Where(s => !s.IsDeleted && s.RepairJobId == repairJobId)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new RepairJobServiceItemDto
            {
                Id = s.Id,
                ServiceCategory = s.ServiceCategory,
                ServiceName = s.ServiceName,
                Quantity = s.Quantity,
                UnitPrice = s.UnitPrice,
                LineTotal = s.LineTotal,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(ct);
    }

    private static RepairJobDto Map(RepairJob r, string mechanicPerformance = "-", string? latestRemarks = null) => new()
    {
        Id = r.Id,
        BranchId = r.BranchId,
        BranchName = r.Branch?.Name ?? string.Empty,
        CustomerId = r.CustomerId,
        CustomerName = r.Customer != null ? $"{r.Customer.FirstName} {r.Customer.LastName}".Trim() : string.Empty,
        VehicleId = r.VehicleId,
        PlateNumber = r.Vehicle?.PlateNumber ?? string.Empty,
        VehicleSummary = r.Vehicle != null ? $"{r.Vehicle.Year} {r.Vehicle.Make} {r.Vehicle.Model}" : string.Empty,
        JobNumber = r.JobNumber,
        ReportedIssue = r.ReportedIssue,
        InspectionNotes = r.InspectionNotes,
        Status = r.Status.ToString(),
        LatestRemarks = latestRemarks,
        EstimatedCost = r.EstimatedCost,
        TotalCost = r.TotalCost,
        AssignedMechanicName = r.Assignments.FirstOrDefault(a => a.IsCurrent)?.MechanicEmployee is { } m
            ? $"{m.FirstName} {m.LastName}".Trim()
            : "Unassigned",
        AssignedMechanicPerformance = r.Assignments.Any(a => a.IsCurrent) ? mechanicPerformance : "-",
        StartedAt = r.StartedAt,
        CompletedAt = r.CompletedAt,
        IsDeleted = r.IsDeleted,
        CreatedAt = r.CreatedAt,
        Services = r.Services?
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new RepairJobServiceItemDto
            {
                Id = s.Id,
                ServiceCategory = s.ServiceCategory,
                ServiceName = s.ServiceName,
                Quantity = s.Quantity,
                UnitPrice = s.UnitPrice,
                LineTotal = s.LineTotal,
                CreatedAt = s.CreatedAt
            }).ToList() ?? new List<RepairJobServiceItemDto>()
    };
}
