using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.DTOs.Tenant.Retention;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.api.Services.Notifications;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.Retention;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class RetentionService : IRetentionService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;
    private readonly IEmailService _emailService;

    public RetentionService(TenantDbContext db, ITenantContext ctx, IEmailService emailService)
    {
        _db = db;
        _ctx = ctx;
        _emailService = emailService;
    }

    // --- Discount & Promotion Management ---

    public async Task<PagedResult<DiscountPromotionDto>> GetDiscountsAsync(
        string? search,
        string? discountType,
        bool includeArchived,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.DiscountPromotions.IgnoreQueryFilters() : _db.DiscountPromotions.AsQueryable();
        q = q.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(discountType))
            q = q.Where(d => d.DiscountType == discountType.Trim());

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(d =>
                d.PromoCode.ToLower().Contains(term) ||
                d.Name.ToLower().Contains(term) ||
                d.EligibilityCriteria.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(d => d.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(d => MapDiscount(d)).ToListAsync(ct);

        return new PagedResult<DiscountPromotionDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    private async Task<bool> IsCallerOwnerAsync(CancellationToken ct)
    {
        if (!_ctx.UserId.HasValue) return false;
        return await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _ctx.UserId.Value && ur.Role.Name == SystemRoles.Owner, ct);
    }

    public async Task<RetentionBiSnapshotDto> GetBiSnapshotAsync(CancellationToken ct = default)
    {
        var branchIds = _ctx.AuthorizedBranchIds;

        var customersQuery = _db.Customers.AsNoTracking().Where(c => !c.IsDeleted);
        if (branchIds.Count > 0) customersQuery = customersQuery.Where(c => branchIds.Contains(c.BranchId));
        var customerIds = await customersQuery.Select(c => c.Id).ToListAsync(ct);

        var jobsQuery = _db.RepairJobs.AsNoTracking().Where(j => !j.IsDeleted && j.Status != RepairJobStatus.Cancelled);
        if (branchIds.Count > 0) jobsQuery = jobsQuery.Where(j => branchIds.Contains(j.BranchId));

        var customerVisits = await jobsQuery
            .GroupBy(j => j.CustomerId)
            .Select(g => new { CustomerId = g.Key, Visits = g.Count(), LastVisit = g.Max(x => x.CreatedAt) })
            .ToListAsync(ct);

        int returningCount = customerVisits.Count(v => v.Visits >= 2);
        int oneTimeCount = customerVisits.Count(v => v.Visits == 1);
        int activeWithVisits = returningCount + oneTimeCount;
        decimal retentionRate = activeWithVisits > 0
            ? Math.Round((decimal)returningCount / activeWithVisits * 100m, 1)
            : 0m;

        var cutoff90 = DateTime.UtcNow.AddDays(-90);
        int inactive90 = customerVisits.Count(v => v.LastVisit < cutoff90);

        var cutoff30 = DateTime.UtcNow.AddDays(-30);
        var payQuery = _db.Payments.AsNoTracking()
            .Where(p => (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) && p.PaidAt >= cutoff30);
        if (branchIds.Count > 0) payQuery = payQuery.Where(p => branchIds.Contains(p.BranchId));
        decimal sales30 = await payQuery.SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

        var fbQuery = _db.CustomerFeedback.AsNoTracking().Where(f => !f.IsDeleted);
        if (branchIds.Count > 0) fbQuery = fbQuery.Where(f => branchIds.Contains(f.BranchId));
        int openComplaints = await fbQuery.CountAsync(f => f.IsComplaint && f.Status != FeedbackStatus.Resolved, ct);
        var ratings = await fbQuery.Where(f => f.Rating.HasValue && f.Rating.Value > 0).Select(f => f.Rating!.Value).ToListAsync(ct);
        decimal avgRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(), 2) : 0m;

        return new RetentionBiSnapshotDto
        {
            ReturningCustomerRatePercent = retentionRate,
            ReturningCustomersCount = returningCount,
            OneTimeCustomersCount = oneTimeCount,
            TotalCustomersCount = customerIds.Count,
            InactiveCustomers90DaysCount = inactive90,
            Sales30Days = sales30,
            OpenComplaintsCount = openComplaints,
            AverageRating = avgRating
        };
    }

    public async Task<DiscountPromotionDto> CreateDiscountAsync(SaveDiscountPromotionRequestDto request, CancellationToken ct = default)
    {
        var code = request.PromoCode.Trim().ToUpperInvariant();
        if (await _db.DiscountPromotions.IgnoreQueryFilters().AnyAsync(d => d.PromoCode == code, ct))
            throw new ConflictException($"Promo code '{code}' already exists.");

        if (request.DiscountType == "Percentage" && request.DiscountValue > 100)
            throw new DomainException("Percentage discount cannot exceed 100%.");

        var isOwner = await IsCallerOwnerAsync(ct);
        var entity = new DiscountPromotion
        {
            PromoCode = code,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            DiscountType = request.DiscountType.Trim(),
            DiscountValue = request.DiscountValue,
            MinimumSpend = request.MinimumSpend,
            EligibilityCriteria = request.EligibilityCriteria.Trim(),
            ValidFrom = request.ValidFrom.Date,
            ValidUntil = request.ValidUntil?.Date,
            BiBasis = string.IsNullOrWhiteSpace(request.BiBasis) ? "Customer Retention Rate" : request.BiBasis.Trim(),
            BiFinding = request.BiFinding?.Trim(),
            ExpectedOutcome = request.ExpectedOutcome?.Trim(),
            ProposedByName = _ctx.Email,
            ApprovalStatus = isOwner ? "Approved" : "Pending",
            ApprovedByUserId = isOwner ? _ctx.UserId : null,
            ApprovedByName = isOwner ? _ctx.Email : null,
            ApprovedAt = isOwner ? DateTime.UtcNow : null,
            IsActive = isOwner,
            CreatedBy = _ctx.UserId
        };

        _db.DiscountPromotions.Add(entity);
        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = isOwner ? "Discount.Created" : "Discount.Proposed",
            EntityName = "Retention",
            EntityId = entity.PromoCode,
            Details = $"Discount '{entity.Name}' ({entity.PromoCode}, {entity.ApprovalStatus}) — BI Basis: {entity.BiBasis}. Finding: {entity.BiFinding}",
            OccurredAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
        return MapDiscount(entity);
    }

    public async Task<DiscountPromotionDto> UpdateDiscountAsync(int id, SaveDiscountPromotionRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.DiscountPromotions.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(DiscountPromotion), id);

        if (request.DiscountType == "Percentage" && request.DiscountValue > 100)
            throw new DomainException("Percentage discount cannot exceed 100%.");

        entity.PromoCode = request.PromoCode.Trim().ToUpperInvariant();
        entity.Name = request.Name.Trim();
        entity.Description = request.Description?.Trim();
        entity.DiscountType = request.DiscountType.Trim();
        entity.DiscountValue = request.DiscountValue;
        entity.MinimumSpend = request.MinimumSpend;
        entity.EligibilityCriteria = request.EligibilityCriteria.Trim();
        entity.ValidFrom = request.ValidFrom.Date;
        entity.ValidUntil = request.ValidUntil?.Date;
        if (!string.IsNullOrWhiteSpace(request.BiBasis)) entity.BiBasis = request.BiBasis.Trim();
        if (!string.IsNullOrWhiteSpace(request.BiFinding)) entity.BiFinding = request.BiFinding.Trim();
        entity.ExpectedOutcome = request.ExpectedOutcome?.Trim();
        entity.IsActive = string.Equals(entity.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase);
        entity.UpdatedBy = _ctx.UserId;

        await _db.SaveChangesAsync(ct);
        return MapDiscount(entity);
    }

    public async Task<DiscountPromotionDto> ReviewDiscountAsync(int id, ReviewProposalRequestDto request, CancellationToken ct = default)
    {
        if (!await IsCallerOwnerAsync(ct))
            throw new ForbiddenException("Only the Owner can approve or reject discount promotion proposals.");

        var entity = await _db.DiscountPromotions.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(DiscountPromotion), id);

        if (!string.Equals(entity.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("This discount promotion has already been reviewed.");

        if (!request.Approve && string.IsNullOrWhiteSpace(request.Remarks))
            throw new DomainException("Please provide a reason when rejecting a proposal.");

        entity.ApprovalStatus = request.Approve ? "Approved" : "Rejected";
        entity.IsActive = request.Approve;
        entity.ApprovedByUserId = _ctx.UserId;
        entity.ApprovedByName = _ctx.Email;
        entity.ApprovedAt = DateTime.UtcNow;
        entity.ApprovalRemarks = request.Remarks?.Trim();
        entity.UpdatedBy = _ctx.UserId;

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = request.Approve ? "Discount.Approved" : "Discount.Rejected",
            EntityName = "Retention",
            EntityId = entity.PromoCode,
            Details = $"Owner {(request.Approve ? "approved" : "rejected")} discount '{entity.Name}' ({entity.PromoCode}). {entity.ApprovalRemarks}".Trim(),
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return MapDiscount(entity);
    }

    public async Task SoftDeleteDiscountAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.DiscountPromotions.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(DiscountPromotion), id);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _ctx.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreDiscountAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.DiscountPromotions.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(DiscountPromotion), id);
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    private static (bool IsEligible, string Reason) EvaluateEligibility(
        DiscountPromotion promo,
        int completedVisits,
        int? daysSinceLastVisit,
        int loyaltyPoints,
        decimal jobCost)
    {
        var today = DateTime.Today;
        if (!string.Equals(promo.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            return (false, $"Not approved (status: {promo.ApprovalStatus}).");

        if (!promo.IsActive)
            return (false, "Promotion is currently inactive.");

        if (today < promo.ValidFrom.Date || (promo.ValidUntil.HasValue && today > promo.ValidUntil.Value.Date))
            return (false, $"Outside validity period ({promo.ValidFrom:MMM dd, yyyy} - {(promo.ValidUntil.HasValue ? promo.ValidUntil.Value.ToString("MMM dd, yyyy") : "No Expiry")}).");

        if (promo.MinimumSpend.HasValue && jobCost < promo.MinimumSpend.Value)
            return (false, $"Job cost ₱{jobCost:N2} is below minimum spend ₱{promo.MinimumSpend.Value:N2}.");

        var criteria = (promo.EligibilityCriteria ?? "All Customers").Trim();
        if (criteria.Contains("Returning", StringComparison.OrdinalIgnoreCase))
        {
            if (completedVisits < 3)
                return (false, $"Requires 3+ completed repairs (customer has {completedVisits}).");
            return (true, $"Qualifies: Returning customer ({completedVisits} completed repairs).");
        }

        if (criteria.Contains("Inactive", StringComparison.OrdinalIgnoreCase))
        {
            if (!daysSinceLastVisit.HasValue || daysSinceLastVisit.Value < 90)
                return (false, $"Requires 90+ days since last visit (last visit: {(daysSinceLastVisit.HasValue ? daysSinceLastVisit.Value + " days ago" : "no prior visits")}).");
            return (true, $"Qualifies: Inactive customer ({daysSinceLastVisit.Value} days since last visit).");
        }

        if (criteria.Contains("First-Time", StringComparison.OrdinalIgnoreCase) || criteria.Contains("First Time", StringComparison.OrdinalIgnoreCase))
        {
            if (completedVisits > 0)
                return (false, $"For first-time customers only (customer already has {completedVisits} prior repair(s)).");
            return (true, "Qualifies: First-time customer (0 prior repairs).");
        }

        if (criteria.Contains("Loyalty", StringComparison.OrdinalIgnoreCase))
        {
            if (loyaltyPoints <= 0)
                return (false, "Requires an active loyalty membership/points balance.");
            return (true, $"Qualifies: Active loyalty member ({loyaltyPoints} pts).");
        }

        return (true, promo.MinimumSpend.HasValue
            ? $"Qualifies: Open to all customers & meets ₱{promo.MinimumSpend.Value:N2} min spend."
            : "Qualifies: Open to all customers.");
    }

    public async Task<JobDiscountEligibilityResponseDto> GetEligibleDiscountsForJobAsync(int repairJobId, CancellationToken ct = default)
    {
        var job = await _db.RepairJobs
            .Include(r => r.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == repairJobId, ct)
            ?? throw new NotFoundException("RepairJob", repairJobId);

        var priorJobs = await _db.RepairJobs.AsNoTracking()
            .Where(r => r.CustomerId == job.CustomerId && r.Id != job.Id && !r.IsDeleted && r.Status != RepairJobStatus.Cancelled)
            .Select(r => r.CreatedAt)
            .ToListAsync(ct);

        int completedVisits = priorJobs.Count;
        int? daysSinceLast = priorJobs.Count > 0
            ? (int)Math.Max(0, (DateTime.UtcNow - priorJobs.Max()).TotalDays)
            : (int?)null;

        int loyaltyPts = await _db.CustomerLoyaltyAccounts.AsNoTracking()
            .Where(a => a.CustomerId == job.CustomerId)
            .SumAsync(a => (int?)a.PointsBalance, ct) ?? 0;

        var promos = await _db.DiscountPromotions.AsNoTracking()
            .Where(d => !d.IsDeleted && d.ApprovalStatus == "Approved" && d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync(ct);

        var jobIdStr = job.Id.ToString();
        bool alreadyDiscounted = await _db.TenantAuditLogs.AsNoTracking()
            .AnyAsync(l => l.Action == "Discount.Applied" && l.EntityName == "RepairJob" && l.EntityId == jobIdStr, ct);

        var items = new List<DiscountEligibilityItemDto>();
        foreach (var promo in promos)
        {
            var (eligible, reason) = alreadyDiscounted
                ? (false, "A discount promotion has already been applied to this repair job.")
                : EvaluateEligibility(promo, completedVisits, daysSinceLast, loyaltyPts, job.TotalCost);
            decimal est = promo.DiscountType == "Percentage"
                ? Math.Round(job.TotalCost * (promo.DiscountValue / 100m), 2)
                : promo.DiscountValue;
            est = Math.Min(est, job.TotalCost);

            items.Add(new DiscountEligibilityItemDto
            {
                DiscountId = promo.Id,
                PromoCode = promo.PromoCode,
                Name = promo.Name,
                DiscountDisplay = promo.DiscountType == "Percentage" ? $"{promo.DiscountValue:0.##}%" : $"₱{promo.DiscountValue:N2}",
                EligibilityCriteria = promo.EligibilityCriteria,
                IsEligible = eligible,
                Reason = reason,
                EstimatedDiscountAmount = est
            });
        }

        return new JobDiscountEligibilityResponseDto
        {
            RepairJobId = job.Id,
            JobNumber = job.JobNumber,
            CustomerName = job.Customer != null ? $"{job.Customer.FirstName} {job.Customer.LastName}".Trim() : "Customer",
            CompletedVisits = completedVisits,
            DaysSinceLastVisit = daysSinceLast,
            LoyaltyPointsBalance = loyaltyPts,
            JobTotalCost = job.TotalCost,
            Promotions = items.OrderByDescending(i => i.IsEligible).ThenBy(i => i.Name).ToList()
        };
    }

    public async Task<ApplyDiscountResponseDto> ApplyDiscountToRepairJobAsync(
        int discountId,
        ApplyDiscountRequestDto request,
        CancellationToken ct = default)
    {
        var promo = await _db.DiscountPromotions.FirstOrDefaultAsync(d => d.Id == discountId, ct)
            ?? throw new NotFoundException(nameof(DiscountPromotion), discountId);

        var job = await _db.RepairJobs.FirstOrDefaultAsync(r => r.Id == request.RepairJobId, ct)
            ?? throw new NotFoundException("RepairJob", request.RepairJobId);

        if (job.Status == RepairJobStatus.Cancelled)
            throw new DomainException("Cannot apply a discount to a cancelled repair job.");

        var jobIdStr = job.Id.ToString();
        bool alreadyDiscounted = await _db.TenantAuditLogs.AsNoTracking()
            .AnyAsync(l => l.Action == "Discount.Applied" && l.EntityName == "RepairJob" && l.EntityId == jobIdStr, ct);
        if (alreadyDiscounted)
            throw new DomainException("A discount promotion has already been applied to this repair job and cannot be applied again.");

        var priorJobs = await _db.RepairJobs.AsNoTracking()
            .Where(r => r.CustomerId == job.CustomerId && r.Id != job.Id && !r.IsDeleted && r.Status != RepairJobStatus.Cancelled)
            .Select(r => r.CreatedAt)
            .ToListAsync(ct);

        int completedVisits = priorJobs.Count;
        int? daysSinceLast = priorJobs.Count > 0 ? (int)Math.Max(0, (DateTime.UtcNow - priorJobs.Max()).TotalDays) : (int?)null;
        int loyaltyPts = await _db.CustomerLoyaltyAccounts.AsNoTracking()
            .Where(a => a.CustomerId == job.CustomerId)
            .SumAsync(a => (int?)a.PointsBalance, ct) ?? 0;

        var (eligible, reason) = EvaluateEligibility(promo, completedVisits, daysSinceLast, loyaltyPts, job.TotalCost);
        if (!eligible)
            throw new DomainException($"Customer does not qualify for '{promo.PromoCode}': {reason}");

        decimal discountAmount = promo.DiscountType == "Percentage"
            ? Math.Round(job.TotalCost * (promo.DiscountValue / 100m), 2)
            : promo.DiscountValue;

        discountAmount = Math.Min(discountAmount, job.TotalCost);
        job.TotalCost = Math.Max(0, job.TotalCost - discountAmount);
        job.UpdatedBy = _ctx.UserId;
        promo.TimesApplied++;

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = job.BranchId,
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = "Discount.Applied",
            EntityName = "RepairJob",
            EntityId = job.Id.ToString(),
            Details = $"Applied promo {promo.PromoCode} ({promo.Name}) to {job.JobNumber}: -₱{discountAmount:N2} (New Total: ₱{job.TotalCost:N2}). {request.Remarks}".Trim(),
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        return new ApplyDiscountResponseDto
        {
            JobNumber = job.JobNumber,
            PromoCode = promo.PromoCode,
            DiscountAmount = discountAmount,
            UpdatedTotalCost = job.TotalCost
        };
    }

    public async Task<EmailCampaignResultDto> NotifyEligibleCustomersForDiscountAsync(int discountId, CancellationToken ct = default)
    {
        var promo = await _db.DiscountPromotions.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == discountId && !d.IsDeleted, ct)
            ?? throw new NotFoundException("DiscountPromotion", discountId);

        if (promo.ApprovalStatus != "Approved" || !promo.IsActive)
            throw new DomainException("Only Owner-approved and active discount promotions can be announced to customers.");

        var branchIds = _ctx.AuthorizedBranchIds;
        var customersQuery = _db.Customers.AsNoTracking().Where(c => !c.IsDeleted && c.IsActive);
        if (branchIds.Count > 0) customersQuery = customersQuery.Where(c => branchIds.Contains(c.BranchId));
        var customers = await customersQuery.ToListAsync(ct);

        var customerIds = customers.Select(c => c.Id).ToList();
        var visitsLookup = await _db.RepairJobs.AsNoTracking()
            .Where(j => customerIds.Contains(j.CustomerId) && !j.IsDeleted && j.Status != RepairJobStatus.Cancelled)
            .GroupBy(j => j.CustomerId)
            .Select(g => new { CustomerId = g.Key, Visits = g.Count(), LastVisit = g.Max(x => x.CreatedAt) })
            .ToDictionaryAsync(x => x.CustomerId, ct);

        var loyaltyLookup = await _db.CustomerLoyaltyAccounts.AsNoTracking()
            .Where(a => customerIds.Contains(a.CustomerId))
            .GroupBy(a => a.CustomerId)
            .Select(g => new { CustomerId = g.Key, Points = g.Sum(x => x.PointsBalance) })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Points, ct);

        int eligibleCount = 0, sentCount = 0, noEmailCount = 0, failedCount = 0;
        var validText = promo.ValidUntil.HasValue
            ? $"{promo.ValidFrom:MMMM dd, yyyy} to {promo.ValidUntil.Value:MMMM dd, yyyy}"
            : $"Starting {promo.ValidFrom:MMMM dd, yyyy} (No Expiry)";
        var discountLabel = promo.DiscountType == "Percentage" ? $"{promo.DiscountValue:0.##}% OFF" : $"₱{promo.DiscountValue:N2} OFF";

        foreach (var c in customers)
        {
            visitsLookup.TryGetValue(c.Id, out var stat);
            int visits = stat?.Visits ?? 0;
            int? daysSinceLast = stat != null ? (int)Math.Max(0, (DateTime.UtcNow - stat.LastVisit).TotalDays) : (int?)null;
            int pts = loyaltyLookup.TryGetValue(c.Id, out var lp) ? lp : 0;

            var (eligible, _) = EvaluateEligibility(promo, visits, daysSinceLast, pts, promo.MinimumSpend ?? 100000m);
            if (!eligible) continue;

            eligibleCount++;
            if (string.IsNullOrWhiteSpace(c.Email))
            {
                noEmailCount++;
                continue;
            }

            var fullName = $"{c.FirstName} {c.LastName}".Trim();
            var subject = $"Special Offer: {promo.Name} ({discountLabel}) — Code: {promo.PromoCode}";
            var html = $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #e2e8f0;border-radius:8px;overflow:hidden;'>
  <div style='background:#15192B;color:#ffffff;padding:18px 24px;'>
    <h2 style='margin:0;font-size:18px;'>{promo.Name}</h2>
  </div>
  <div style='padding:24px;color:#0f172a;line-height:1.6;'>
    <p>Hi <strong>{fullName}</strong>,</p>
    <p>Great news! You qualify for our exclusive promotion: <strong>{promo.Name} ({discountLabel})</strong>.</p>
    <div style='background:#eff6ff;border:1px solid #bfdbfe;border-radius:6px;padding:14px 18px;margin:16px 0;'>
      <p style='margin:0;font-size:15px;'>Promo Code: <strong style='color:#1d4ed8;font-size:17px;'>{promo.PromoCode}</strong></p>
      <p style='margin:6px 0 0 0;color:#475569;'>Validity: <strong>{validText}</strong></p>
      {(promo.MinimumSpend.HasValue ? $"<p style='margin:4px 0 0 0;color:#475569;'>Minimum Spend: ₱{promo.MinimumSpend.Value:N2}</p>" : "")}
    </div>
    <p style='color:#475569;font-size:13px;'>Simply mention promo code <strong>{promo.PromoCode}</strong> on your next visit to claim your discount!</p>
  </div>
</div>";

            var res = await _emailService.SendEmailAsync(c.Email, subject, html, ct);
            if (res.Sent) sentCount++;
            else failedCount++;

            _db.Notifications.Add(new Notification
            {
                BranchId = c.BranchId,
                NotificationType = "DiscountPromoEmail",
                Title = subject,
                Message = $"Promo {promo.PromoCode} ({discountLabel}) sent to {c.Email}.",
                DeliveryStatus = res.Sent ? "Sent" : (res.SkippedNotConfigured ? "Queued (SMTP not configured)" : $"Failed: {res.Error}"),
                CreatedBy = _ctx.UserId
            });
        }

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = "Retention.PromoEmailCampaign",
            EntityName = "Retention",
            EntityId = promo.PromoCode,
            Details = $"Notified eligible customers for {promo.PromoCode}: {sentCount} sent, {noEmailCount} without email, {failedCount} failed (out of {eligibleCount} eligible).",
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        var summary = !_emailService.IsConfigured
            ? $"Found {eligibleCount} eligible customer(s) ({noEmailCount} missing email). Configure EmailSettings in appsettings.Production.json to deliver emails."
            : $"Promotion '{promo.PromoCode}' emailed to {sentCount} of {eligibleCount} eligible customer(s) ({noEmailCount} no email, {failedCount} failed).";

        return new EmailCampaignResultDto
        {
            CampaignName = promo.Name,
            EligibleCount = eligibleCount,
            SentCount = sentCount,
            SkippedNoEmailCount = noEmailCount,
            FailedCount = failedCount,
            SmtpConfigured = _emailService.IsConfigured,
            SummaryMessage = summary
        };
    }

    public async Task<EmailCampaignResultDto> SendWinBackEmailsAsync(CancellationToken ct = default)
    {
        var branchIds = _ctx.AuthorizedBranchIds;
        var customersQuery = _db.Customers.AsNoTracking().Where(c => !c.IsDeleted && c.IsActive);
        if (branchIds.Count > 0) customersQuery = customersQuery.Where(c => branchIds.Contains(c.BranchId));
        var customers = await customersQuery.ToListAsync(ct);

        var customerIds = customers.Select(c => c.Id).ToList();
        var cutoff90 = DateTime.UtcNow.AddDays(-90);

        var lastVisits = await _db.RepairJobs.AsNoTracking()
            .Where(j => customerIds.Contains(j.CustomerId) && !j.IsDeleted && j.Status != RepairJobStatus.Cancelled)
            .GroupBy(j => j.CustomerId)
            .Select(g => new { CustomerId = g.Key, LastVisit = g.Max(x => x.CreatedAt) })
            .Where(x => x.LastVisit < cutoff90)
            .ToDictionaryAsync(x => x.CustomerId, x => x.LastVisit, ct);

        int eligibleCount = 0, sentCount = 0, noEmailCount = 0, failedCount = 0;

        foreach (var c in customers)
        {
            if (!lastVisits.TryGetValue(c.Id, out var lastVisit)) continue;
            eligibleCount++;

            if (string.IsNullOrWhiteSpace(c.Email))
            {
                noEmailCount++;
                continue;
            }

            var fullName = $"{c.FirstName} {c.LastName}".Trim();
            var daysInactive = Math.Max(90, (int)(DateTime.UtcNow - lastVisit).TotalDays);
            var subject = "We miss you! Free Vehicle Checkup + 10% Off Your Next Service";
            var html = $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #e2e8f0;border-radius:8px;overflow:hidden;'>
  <div style='background:#15192B;color:#ffffff;padding:18px 24px;'>
    <h2 style='margin:0;font-size:18px;'>We Miss You at AutoResync!</h2>
  </div>
  <div style='padding:24px;color:#0f172a;line-height:1.6;'>
    <p>Hi <strong>{fullName}</strong>,</p>
    <p>It has been <strong>{daysInactive} days</strong> since your last visit on {lastVisit:MMMM dd, yyyy}.</p>
    <div style='background:#fef3c7;border:1px solid #fde68a;border-radius:6px;padding:14px 18px;margin:16px 0;'>
      <p style='margin:0;font-size:15px;'><strong>We miss you! Bring your vehicle in for a free checkup + 10% off your next repair service.</strong></p>
    </div>
    <p style='color:#475569;font-size:13px;'>Reply to this email or drop by any of our branches to book your preventive maintenance checkup.</p>
  </div>
</div>";

            var res = await _emailService.SendEmailAsync(c.Email, subject, html, ct);
            if (res.Sent) sentCount++;
            else failedCount++;

            _db.Notifications.Add(new Notification
            {
                BranchId = c.BranchId,
                NotificationType = "WinBack90DayEmail",
                Title = subject,
                Message = $"90+ day win-back email to {c.Email} (last visit {lastVisit:MMMM dd, yyyy}).",
                DeliveryStatus = res.Sent ? "Sent" : (res.SkippedNotConfigured ? "Queued (SMTP not configured)" : $"Failed: {res.Error}"),
                CreatedBy = _ctx.UserId
            });
        }

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = "Retention.WinBackCampaign",
            EntityName = "Retention",
            Details = $"90+ Day Win-Back campaign: {sentCount} sent, {noEmailCount} without email, {failedCount} failed (out of {eligibleCount} inactive customers).",
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        var summary = eligibleCount == 0
            ? "No customers are currently inactive for 90+ days."
            : (!_emailService.IsConfigured
                ? $"Found {eligibleCount} inactive customer(s) (90+ days). Configure EmailSettings in appsettings.Production.json to deliver emails."
                : $"Win-back email sent to {sentCount} of {eligibleCount} inactive customer(s) ({noEmailCount} no email, {failedCount} failed).");

        return new EmailCampaignResultDto
        {
            CampaignName = "90+ Day Inactive Win-Back",
            EligibleCount = eligibleCount,
            SentCount = sentCount,
            SkippedNoEmailCount = noEmailCount,
            FailedCount = failedCount,
            SmtpConfigured = _emailService.IsConfigured,
            SummaryMessage = summary
        };
    }

    // --- Retention Documentation (Based on BI) ---

    public async Task<PagedResult<RetentionStrategyDocDto>> GetDocsAsync(
        string? search,
        string? strategyType,
        string? status,
        bool includeArchived,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.RetentionStrategyDocs.IgnoreQueryFilters() : _db.RetentionStrategyDocs.AsQueryable();
        q = q.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(strategyType))
            q = q.Where(d => d.StrategyType == strategyType.Trim());
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(d => d.Status == status.Trim());

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(d =>
                d.ReferenceCode.ToLower().Contains(term) ||
                d.Title.ToLower().Contains(term) ||
                d.BiFinding.ToLower().Contains(term) ||
                d.Reason.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(d => d.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(d => MapDoc(d)).ToListAsync(ct);

        return new PagedResult<RetentionStrategyDocDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<RetentionStrategyDocDto> CreateDocAsync(SaveRetentionStrategyDocRequestDto request, CancellationToken ct = default)
    {
        var entity = new RetentionStrategyDoc
        {
            ReferenceCode = $"RET-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Title = request.Title.Trim(),
            StrategyType = request.StrategyType.Trim(),
            BiSource = request.BiSource.Trim(),
            BiFinding = request.BiFinding.Trim(),
            Reason = request.Reason.Trim(),
            LinkedProgramOrPromo = request.LinkedProgramOrPromo?.Trim(),
            ExpectedOutcome = request.ExpectedOutcome?.Trim(),
            Status = request.Status.Trim(),
            DocumentedByEmail = _ctx.Email,
            CreatedBy = _ctx.UserId
        };

        _db.RetentionStrategyDocs.Add(entity);
        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = "RetentionDoc.Created",
            EntityName = nameof(RetentionStrategyDoc),
            EntityId = entity.ReferenceCode,
            Details = $"Documented {entity.StrategyType} '{entity.Title}' based on BI {entity.BiSource}: {entity.BiFinding}",
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return MapDoc(entity);
    }

    public async Task<RetentionStrategyDocDto> UpdateDocAsync(int id, SaveRetentionStrategyDocRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.RetentionStrategyDocs.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(RetentionStrategyDoc), id);

        entity.Title = request.Title.Trim();
        entity.StrategyType = request.StrategyType.Trim();
        entity.BiSource = request.BiSource.Trim();
        entity.BiFinding = request.BiFinding.Trim();
        entity.Reason = request.Reason.Trim();
        entity.LinkedProgramOrPromo = request.LinkedProgramOrPromo?.Trim();
        entity.ExpectedOutcome = request.ExpectedOutcome?.Trim();
        entity.Status = request.Status.Trim();
        entity.UpdatedBy = _ctx.UserId;

        await _db.SaveChangesAsync(ct);
        return MapDoc(entity);
    }

    public async Task SoftDeleteDocAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.RetentionStrategyDocs.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(RetentionStrategyDoc), id);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _ctx.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreDocAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.RetentionStrategyDocs.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(nameof(RetentionStrategyDoc), id);
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<RetentionLogEntryDto>> GetLogsAsync(
        string? search,
        string? actionFilter,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);

        var q = _db.TenantAuditLogs.AsNoTracking()
            .Where(l =>
                l.EntityName == "Retention" ||
                l.EntityName == "RetentionAction" ||
                l.EntityName == nameof(RetentionStrategyDoc) ||
                l.Action.StartsWith("Retention.") ||
                l.Action.StartsWith("RetentionAction:") ||
                l.Action.StartsWith("Discount."));

        if (!string.IsNullOrWhiteSpace(actionFilter))
        {
            var f = actionFilter.Trim();
            q = q.Where(l => l.Action.Contains(f));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(l =>
                l.Action.ToLower().Contains(term) ||
                (l.ActorEmail != null && l.ActorEmail.ToLower().Contains(term)) ||
                (l.EntityId != null && l.EntityId.ToLower().Contains(term)) ||
                (l.Details != null && l.Details.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(l => l.OccurredAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        var items = rows.Select(l => new RetentionLogEntryDto
        {
            Id = l.Id,
            OccurredAt = l.OccurredAt,
            ActorEmail = l.ActorEmail ?? "System",
            Action = l.Action,
            Reference = l.EntityId ?? "-",
            Details = l.Details ?? string.Empty
        }).ToList();

        return new PagedResult<RetentionLogEntryDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<RetentionLogEntryDto> AddLogNoteAsync(CreateRetentionLogNoteRequestDto request, CancellationToken ct = default)
    {
        var log = new TenantAuditLog
        {
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = "Retention.BiStrategyLog",
            EntityName = "Retention",
            EntityId = request.StrategyType.Trim(),
            Details = $"[{request.StrategyType.Trim()}] BI Finding: {request.BiFinding.Trim()} | Reason: {request.Reason.Trim()}",
            OccurredAt = DateTime.UtcNow
        };
        _db.TenantAuditLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        return new RetentionLogEntryDto
        {
            Id = log.Id,
            OccurredAt = log.OccurredAt,
            ActorEmail = log.ActorEmail ?? "Management",
            Action = log.Action,
            Reference = log.EntityId ?? "-",
            Details = log.Details ?? string.Empty
        };
    }

    private static DiscountPromotionDto MapDiscount(DiscountPromotion d) => new()
    {
        Id = d.Id,
        PromoCode = d.PromoCode,
        Name = d.Name,
        Description = d.Description,
        DiscountType = d.DiscountType,
        DiscountValue = d.DiscountValue,
        MinimumSpend = d.MinimumSpend,
        EligibilityCriteria = d.EligibilityCriteria,
        CreatedAt = d.CreatedAt,
        ValidFrom = d.ValidFrom,
        ValidUntil = d.ValidUntil,
        TimesApplied = d.TimesApplied,
        BiBasis = d.BiBasis,
        BiFinding = d.BiFinding,
        ExpectedOutcome = d.ExpectedOutcome,
        ApprovalStatus = string.IsNullOrWhiteSpace(d.ApprovalStatus) ? "Approved" : d.ApprovalStatus,
        ProposedByName = d.ProposedByName,
        ApprovedByName = d.ApprovedByName,
        ApprovedAt = d.ApprovedAt,
        ApprovalRemarks = d.ApprovalRemarks,
        IsActive = d.IsActive,
        IsDeleted = d.IsDeleted
    };

    private static RetentionStrategyDocDto MapDoc(RetentionStrategyDoc d) => new()
    {
        Id = d.Id,
        ReferenceCode = d.ReferenceCode,
        Title = d.Title,
        StrategyType = d.StrategyType,
        BiSource = d.BiSource,
        BiFinding = d.BiFinding,
        Reason = d.Reason,
        LinkedProgramOrPromo = d.LinkedProgramOrPromo,
        ExpectedOutcome = d.ExpectedOutcome,
        Status = d.Status,
        DocumentedByEmail = d.DocumentedByEmail,
        CreatedAt = d.CreatedAt,
        IsDeleted = d.IsDeleted
    };
}
