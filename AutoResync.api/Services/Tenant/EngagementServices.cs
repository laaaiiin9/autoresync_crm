using AutoResync.api.DTOs.Tenant.Feedback;
using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.DTOs.Tenant.Notifications;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class FeedbackService : IFeedbackService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public FeedbackService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<FeedbackDto>> GetAllAsync(string? search, bool? isComplaint, int? branchId, int? rating, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.CustomerFeedback.IgnoreQueryFilters() : _db.CustomerFeedback.AsQueryable();
        q = q.Include(f => f.Customer).AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(f => _tenantContext.AuthorizedBranchIds.Contains(f.BranchId));
        if (branchId.HasValue) q = q.Where(f => f.BranchId == branchId.Value);
        if (rating.HasValue) q = q.Where(f => f.Rating == rating.Value);

        if (isComplaint.HasValue)
        {
            q = q.Where(f => f.IsComplaint == isComplaint.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(f => f.ReferenceNumber.ToLower().Contains(term) || f.Subject.ToLower().Contains(term) || f.Customer.FirstName.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(f => f.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(f => Map(f)).ToListAsync(ct);
        return new PagedResult<FeedbackDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<FeedbackDto> CreateAsync(SaveFeedbackRequestDto request, CancellationToken ct = default)
    {
        var entity = new CustomerFeedback
        {
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            RepairJobId = request.RepairJobId,
            ReferenceNumber = $"FB-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Category = request.Category.Trim(),
            IsComplaint = request.IsComplaint,
            Rating = request.Rating,
            Subject = request.Subject.Trim(),
            Comments = request.Comments.Trim(),
            Status = request.Status,
            ResolutionNotes = request.ResolutionNotes?.Trim(),
            CreatedBy = _tenantContext.UserId
        };
        _db.CustomerFeedback.Add(entity);
        await _db.SaveChangesAsync(ct);
        var loaded = await _db.CustomerFeedback.Include(f => f.Customer).AsNoTracking().FirstAsync(f => f.Id == entity.Id, ct);
        return Map(loaded);
    }

    public async Task<FeedbackDto> UpdateAsync(int id, SaveFeedbackRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.CustomerFeedback.FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerFeedback), id);
        entity.Category = request.Category.Trim();
        entity.IsComplaint = request.IsComplaint;
        entity.Rating = request.Rating;
        entity.Subject = request.Subject.Trim();
        entity.Comments = request.Comments.Trim();
        entity.Status = request.Status;
        entity.ResolutionNotes = request.ResolutionNotes?.Trim();
        if (request.Status == FeedbackStatus.Resolved && !entity.ResolvedAt.HasValue)
            entity.ResolvedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
        var loaded = await _db.CustomerFeedback.Include(f => f.Customer).AsNoTracking().FirstAsync(f => f.Id == id, ct);
        return Map(loaded);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.CustomerFeedback.FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerFeedback), id);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.CustomerFeedback.IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerFeedback), id);
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    private static FeedbackDto Map(CustomerFeedback f) => new()
    {
        Id = f.Id,
        BranchId = f.BranchId,
        CustomerId = f.CustomerId,
        CustomerName = f.Customer != null ? $"{f.Customer.FirstName} {f.Customer.LastName}".Trim() : string.Empty,
        RepairJobId = f.RepairJobId,
        ReferenceNumber = f.ReferenceNumber,
        Category = f.Category,
        IsComplaint = f.IsComplaint,
        Rating = f.Rating,
        Subject = f.Subject,
        Comments = f.Comments,
        Status = f.Status.ToString(),
        ResolutionNotes = f.ResolutionNotes,
        IsDeleted = f.IsDeleted,
        CreatedAt = f.CreatedAt
    };
}

public sealed class LoyaltyService : ILoyaltyService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public LoyaltyService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<LoyaltyProgramDto>> GetProgramsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.LoyaltyPrograms.IgnoreQueryFilters() : _db.LoyaltyPrograms.AsQueryable();
        q = q.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(p => p.Name).Skip((page - 1) * size).Take(size)
            .Select(p => Map(p)).ToListAsync(ct);
        return new PagedResult<LoyaltyProgramDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<IReadOnlyList<CustomerLoyaltyBalanceDto>> GetCustomerBalancesAsync(
        int? loyaltyProgramId,
        string? search,
        CancellationToken ct = default)
    {
        var customersQuery = _db.Customers.AsNoTracking().Where(c => !c.IsDeleted && c.IsActive);
        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            customersQuery = customersQuery.Where(c => _tenantContext.AuthorizedBranchIds.Contains(c.BranchId));

        var customers = await customersQuery.OrderBy(c => c.FirstName).ThenBy(c => c.LastName).ToListAsync(ct);
        var customerIds = customers.Select(c => c.Id).ToList();

        var accountsQuery = _db.CustomerLoyaltyAccounts
            .Include(a => a.LoyaltyProgram)
            .AsNoTracking()
            .Where(a => customerIds.Contains(a.CustomerId));

        if (loyaltyProgramId.HasValue)
            accountsQuery = accountsQuery.Where(a => a.LoyaltyProgramId == loyaltyProgramId.Value);

        var accountsByCustomer = (await accountsQuery.ToListAsync(ct))
            .GroupBy(a => a.CustomerId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.PointsBalance).First());

        var visitsLookup = await _db.RepairJobs.AsNoTracking()
            .Where(j => customerIds.Contains(j.CustomerId) && j.Status != RepairJobStatus.Cancelled)
            .GroupBy(j => j.CustomerId)
            .Select(g => new { CustomerId = g.Key, Visits = g.Count() })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Visits, ct);

        var rows = new List<CustomerLoyaltyBalanceDto>();
        foreach (var c in customers)
        {
            accountsByCustomer.TryGetValue(c.Id, out var acc);
            if (loyaltyProgramId.HasValue && acc == null) continue;

            var fullName = (c.FirstName + " " + c.LastName).Trim();
            var programName = acc?.LoyaltyProgram?.Name ?? "Not Enrolled";

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                bool match =
                    fullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (c.CustomerCode != null && c.CustomerCode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    programName.Contains(term, StringComparison.OrdinalIgnoreCase);
                if (!match) continue;
            }

            rows.Add(new CustomerLoyaltyBalanceDto
            {
                CustomerId = c.Id,
                CustomerCode = c.CustomerCode ?? string.Empty,
                CustomerName = fullName,
                LoyaltyProgramId = acc?.LoyaltyProgramId ?? 0,
                ProgramName = programName,
                PointsBalance = acc?.PointsBalance ?? 0,
                LifetimePointsEarned = acc?.LifetimePointsEarned ?? 0,
                LifetimePointsRedeemed = acc?.LifetimePointsRedeemed ?? 0,
                LastActivityAt = acc != null ? (acc.UpdatedAt ?? acc.CreatedAt) : c.CreatedAt,
                TotalVisits = visitsLookup.TryGetValue(c.Id, out var v) ? v : 0
            });
        }

        return rows
            .OrderByDescending(r => r.PointsBalance)
            .ThenByDescending(r => r.TotalVisits)
            .ThenBy(r => r.CustomerName)
            .ToList();
    }

    private async Task<bool> IsCallerOwnerAsync(CancellationToken ct)
    {
        if (!_tenantContext.UserId.HasValue) return false;
        return await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value && ur.Role.Name == SystemRoles.Owner, ct);
    }

    public async Task<LoyaltyProgramDto> CreateProgramAsync(SaveLoyaltyProgramRequestDto request, CancellationToken ct = default)
    {
        var isOwner = await IsCallerOwnerAsync(ct);
        var entity = new LoyaltyProgram
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            PointsPerCurrencyUnit = request.PointsPerCurrencyUnit,
            CurrencyValuePerPoint = request.CurrencyValuePerPoint,
            MinimumRedeemablePoints = request.MinimumRedeemablePoints,
            ValidFrom = request.ValidFrom == default ? DateTime.UtcNow.Date : request.ValidFrom.Date,
            ValidUntil = request.ValidUntil?.Date,
            BiBasis = string.IsNullOrWhiteSpace(request.BiBasis) ? "Customer Retention Rate" : request.BiBasis.Trim(),
            BiFinding = request.BiFinding?.Trim(),
            ExpectedOutcome = request.ExpectedOutcome?.Trim(),
            ProposedByName = _tenantContext.Email,
            ApprovalStatus = isOwner ? "Approved" : "Pending",
            ApprovedByUserId = isOwner ? _tenantContext.UserId : null,
            ApprovedByName = isOwner ? _tenantContext.Email : null,
            ApprovedAt = isOwner ? DateTime.UtcNow : null,
            IsActive = isOwner,
            CreatedBy = _tenantContext.UserId
        };
        _db.LoyaltyPrograms.Add(entity);
        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = isOwner ? "Retention.LoyaltyProgramCreated" : "Retention.LoyaltyProgramProposed",
            EntityName = nameof(LoyaltyProgram),
            EntityId = entity.Name,
            Details = $"Loyalty program '{entity.Name}' ({entity.ApprovalStatus}) — BI Basis: {entity.BiBasis}. Finding: {entity.BiFinding}"
        });
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<LoyaltyProgramDto> UpdateProgramAsync(int id, SaveLoyaltyProgramRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.LoyaltyPrograms.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(LoyaltyProgram), id);
        entity.Name = request.Name.Trim();
        entity.Description = request.Description?.Trim();
        entity.PointsPerCurrencyUnit = request.PointsPerCurrencyUnit;
        entity.CurrencyValuePerPoint = request.CurrencyValuePerPoint;
        entity.MinimumRedeemablePoints = request.MinimumRedeemablePoints;
        if (request.ValidFrom != default) entity.ValidFrom = request.ValidFrom.Date;
        entity.ValidUntil = request.ValidUntil?.Date;
        if (!string.IsNullOrWhiteSpace(request.BiBasis)) entity.BiBasis = request.BiBasis.Trim();
        if (!string.IsNullOrWhiteSpace(request.BiFinding)) entity.BiFinding = request.BiFinding.Trim();
        entity.ExpectedOutcome = request.ExpectedOutcome?.Trim();
        entity.UpdatedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<LoyaltyProgramDto> ReviewProgramAsync(int id, ReviewProposalRequestDto request, CancellationToken ct = default)
    {
        if (!await IsCallerOwnerAsync(ct))
        {
            throw new ForbiddenException("Only the Owner can approve or reject loyalty program proposals.");
        }

        var entity = await _db.LoyaltyPrograms.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(LoyaltyProgram), id);

        if (!string.Equals(entity.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("This loyalty program has already been reviewed.");
        }

        if (!request.Approve && string.IsNullOrWhiteSpace(request.Remarks))
        {
            throw new DomainException("Please provide a reason when rejecting a proposal.");
        }

        entity.ApprovalStatus = request.Approve ? "Approved" : "Rejected";
        entity.IsActive = request.Approve;
        entity.ApprovedByUserId = _tenantContext.UserId;
        entity.ApprovedByName = _tenantContext.Email;
        entity.ApprovedAt = DateTime.UtcNow;
        entity.ApprovalRemarks = request.Remarks?.Trim();
        entity.UpdatedBy = _tenantContext.UserId;

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = request.Approve ? "Retention.LoyaltyProgramApproved" : "Retention.LoyaltyProgramRejected",
            EntityName = nameof(LoyaltyProgram),
            EntityId = entity.Id.ToString(),
            Details = $"Owner {(request.Approve ? "approved" : "rejected")} loyalty program '{entity.Name}'. {entity.ApprovalRemarks}".Trim()
        });

        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task SoftDeleteProgramAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.LoyaltyPrograms.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(LoyaltyProgram), id);
        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreProgramAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.LoyaltyPrograms.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(LoyaltyProgram), id);
        entity.IsDeleted = false;
        entity.IsActive = true;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<int> AwardPointsAsync(LoyaltyPointsActionDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Remarks))
            throw new DomainException("A reason is required when awarding loyalty points.");

        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw new NotFoundException("Customer", request.CustomerId);
        var program = await _db.LoyaltyPrograms.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.LoyaltyProgramId, ct)
            ?? throw new NotFoundException("LoyaltyProgram", request.LoyaltyProgramId);

        var account = await _db.CustomerLoyaltyAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == request.CustomerId && a.LoyaltyProgramId == request.LoyaltyProgramId, ct);

        if (account is null)
        {
            account = new CustomerLoyaltyAccount
            {
                CustomerId = request.CustomerId,
                LoyaltyProgramId = request.LoyaltyProgramId
            };
            _db.CustomerLoyaltyAccounts.Add(account);
            await _db.SaveChangesAsync(ct);
        }

        account.PointsBalance += request.Points;
        account.LifetimePointsEarned += request.Points;

        _db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerLoyaltyAccountId = account.Id,
            TransactionType = "Earned",
            Points = request.Points,
            Remarks = request.Remarks.Trim()
        });

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = customer.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "Retention.LoyaltyPointsAwarded",
            EntityName = "Retention",
            EntityId = customer.CustomerCode,
            Details = $"Awarded +{request.Points} pts to {customer.FirstName} {customer.LastName} ({customer.CustomerCode}) under '{program.Name}' (New Balance: {account.PointsBalance} pts). Reason: {request.Remarks.Trim()}",
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return account.PointsBalance;
    }

    public async Task<int> RedeemPointsAsync(LoyaltyPointsActionDto request, CancellationToken ct = default)
    {
        if (!request.RepairJobId.HasValue)
            throw new DomainException("Please select an active repair job to apply the redeemed loyalty points.");

        var account = await _db.CustomerLoyaltyAccounts
            .Include(a => a.LoyaltyProgram)
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.CustomerId == request.CustomerId && a.LoyaltyProgramId == request.LoyaltyProgramId, ct)
            ?? throw new NotFoundException("CustomerLoyaltyAccount", request.CustomerId);

        if (request.Points < account.LoyaltyProgram.MinimumRedeemablePoints)
            throw new DomainException($"Minimum redeemable points is {account.LoyaltyProgram.MinimumRedeemablePoints}.");
        if (account.PointsBalance < request.Points)
            throw new DomainException("Insufficient loyalty points balance.");

        var job = await _db.RepairJobs.FirstOrDefaultAsync(r => r.Id == request.RepairJobId.Value, ct)
            ?? throw new NotFoundException("RepairJob", request.RepairJobId.Value);

        if (job.CustomerId != request.CustomerId)
            throw new DomainException("The selected repair job does not belong to this customer.");
        if (job.Status == RepairJobStatus.Completed || job.Status == RepairJobStatus.Cancelled)
            throw new DomainException("Loyalty points can only be redeemed on an active (non-completed, non-cancelled) repair job.");

        var pesoValue = Math.Round(request.Points * account.LoyaltyProgram.CurrencyValuePerPoint, 2);
        var appliedDiscount = Math.Min(pesoValue, job.TotalCost);
        job.TotalCost = Math.Max(0, job.TotalCost - appliedDiscount);
        job.UpdatedBy = _tenantContext.UserId;

        account.PointsBalance -= request.Points;
        account.LifetimePointsRedeemed += request.Points;

        var remarks = string.IsNullOrWhiteSpace(request.Remarks)
            ? $"Redeemed {request.Points} pts (-₱{appliedDiscount:N2}) on {job.JobNumber}"
            : $"{request.Remarks.Trim()} (Applied -₱{appliedDiscount:N2} to {job.JobNumber})";

        _db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerLoyaltyAccountId = account.Id,
            TransactionType = "Redeemed",
            Points = -request.Points,
            Remarks = remarks
        });

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = job.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "Retention.LoyaltyPointsRedeemed",
            EntityName = "Retention",
            EntityId = job.JobNumber,
            Details = $"Redeemed {request.Points} pts (-₱{appliedDiscount:N2}) for {account.Customer.FirstName} {account.Customer.LastName} on active job {job.JobNumber} (New Job Total: ₱{job.TotalCost:N2}, Remaining Balance: {account.PointsBalance} pts). {request.Remarks}".Trim(),
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return account.PointsBalance;
    }

    private static LoyaltyProgramDto Map(LoyaltyProgram p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        PointsPerCurrencyUnit = p.PointsPerCurrencyUnit,
        CurrencyValuePerPoint = p.CurrencyValuePerPoint,
        MinimumRedeemablePoints = p.MinimumRedeemablePoints,
        CreatedAt = p.CreatedAt,
        ValidFrom = p.ValidFrom,
        ValidUntil = p.ValidUntil,
        BiBasis = p.BiBasis,
        BiFinding = p.BiFinding,
        ExpectedOutcome = p.ExpectedOutcome,
        ApprovalStatus = string.IsNullOrWhiteSpace(p.ApprovalStatus) ? "Approved" : p.ApprovalStatus,
        ProposedByName = p.ProposedByName,
        ApprovedByName = p.ApprovedByName,
        ApprovedAt = p.ApprovedAt,
        ApprovalRemarks = p.ApprovalRemarks,
        IsActive = p.IsActive,
        IsDeleted = p.IsDeleted
    };
}

public sealed class NotificationService : INotificationService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public NotificationService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<NotificationDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = _db.Notifications.AsNoTracking()
            .Where(n => n.RecipientUserId == null || n.RecipientUserId == _tenantContext.UserId);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                NotificationType = n.NotificationType,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                DeliveryStatus = n.DeliveryStatus,
                CreatedAt = n.CreatedAt
            }).ToListAsync(ct);

        return new PagedResult<NotificationDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task MarkAsReadAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException("Notification", id);
        entity.IsRead = true;
        entity.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }
}
