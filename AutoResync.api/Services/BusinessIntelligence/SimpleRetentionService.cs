using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.BusinessIntelligence;

public interface ISimpleRetentionService
{
    Task<IReadOnlyList<SimpleRetentionCandidateDto>> GetCandidatesAsync(int? branchId, CancellationToken ct = default);
    Task ExecuteActionAsync(ExecuteSimpleRetentionRequestDto request, CancellationToken ct = default);
    Task<IReadOnlyList<SimpleRetentionLogDto>> GetHistoryAsync(CancellationToken ct = default);
}

public sealed class SimpleRetentionService : ISimpleRetentionService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;

    public SimpleRetentionService(TenantDbContext db, ITenantContext ctx)
    {
        _db = db;
        _ctx = ctx;
    }

    public async Task<IReadOnlyList<SimpleRetentionCandidateDto>> GetCandidatesAsync(int? branchId, CancellationToken ct = default)
    {
        var q = _db.Customers
            .Include(c => c.Branch)
            .AsNoTracking()
            .Where(c => c.IsActive);

        if (_ctx.AuthorizedBranchIds.Count > 0)
            q = q.Where(c => _ctx.AuthorizedBranchIds.Contains(c.BranchId));
        if (branchId.HasValue)
            q = q.Where(c => c.BranchId == branchId.Value);

        var customers = await q.ToListAsync(ct);
        var customerIds = customers.Select(c => c.Id).ToList();

        var jobStats = await _db.RepairJobs.AsNoTracking()
            .Where(j => customerIds.Contains(j.CustomerId) && j.Status != RepairJobStatus.Cancelled)
            .GroupBy(j => j.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                Completed = g.Count(x => x.Status == RepairJobStatus.Completed),
                LastVisit = g.Max(x => (DateTime?)x.CreatedAt)
            })
            .ToDictionaryAsync(x => x.CustomerId, ct);

        var complaintCustomerIds = await _db.CustomerFeedback.AsNoTracking()
            .Where(f => customerIds.Contains(f.CustomerId) && (f.IsComplaint || (f.Rating.HasValue && f.Rating <= 2)))
            .Select(f => f.CustomerId)
            .Distinct()
            .ToListAsync(ct);

        var complaintSet = complaintCustomerIds.ToHashSet();
        var cutoff90Days = DateTime.UtcNow.AddDays(-90);
        var results = new List<SimpleRetentionCandidateDto>();

        foreach (var c in customers)
        {
            jobStats.TryGetValue(c.Id, out var stat);
            var completed = stat?.Completed ?? 0;
            var lastVisit = stat?.LastVisit;

            string finding;
            string suggestion;

            if (complaintSet.Contains(c.Id))
            {
                finding = "Logged complaint or low satisfaction rating";
                suggestion = "Customer Complaint Resolution";
            }
            else if (lastVisit.HasValue && lastVisit.Value < cutoff90Days)
            {
                finding = $"Inactive for {(int)(DateTime.UtcNow - lastVisit.Value).TotalDays} days";
                suggestion = "Customer Win-back Campaign";
            }
            else if (completed >= 3)
            {
                finding = $"Frequent returning customer ({completed} completed repairs)";
                suggestion = "Customer Loyalty Rewards";
            }
            else if (completed >= 1)
            {
                finding = "Completed repair — eligible for maintenance reminder / follow-up";
                suggestion = "Post-Service Follow-up";
            }
            else
            {
                finding = "Registered customer with no repair job yet";
                suggestion = "Preventive Maintenance Reminder";
            }

            results.Add(new SimpleRetentionCandidateDto
            {
                CustomerId = c.Id,
                CustomerCode = c.CustomerCode,
                CustomerName = $"{c.FirstName} {c.LastName}".Trim(),
                ContactNumber = c.ContactNumber,
                BranchName = c.Branch?.Name ?? string.Empty,
                CompletedRepairs = completed,
                LastVisitDate = lastVisit,
                BiFinding = finding,
                SuggestedAction = suggestion
            });
        }

        return results
            .OrderByDescending(r => complaintSet.Contains(r.CustomerId))
            .ThenBy(r => r.LastVisitDate ?? DateTime.MinValue)
            .ToList();
    }

    public async Task ExecuteActionAsync(ExecuteSimpleRetentionRequestDto request, CancellationToken ct = default)
    {
        var customerLabel = "All / Targeted Segment";
        int? branchId = null;

        if (request.CustomerId.HasValue)
        {
            var customer = await _db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, ct);
            if (customer != null)
            {
                customerLabel = $"{customer.FirstName} {customer.LastName} ({customer.CustomerCode})".Trim();
                branchId = customer.BranchId;
            }
        }

        var details = $"Target: {customerLabel} | BI Finding: {request.BiFinding.Trim()} | Reason/Notes: {request.ReasonAndNotes.Trim()}";

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = branchId,
            ActorUserId = _ctx.UserId,
            ActorEmail = _ctx.Email,
            Action = $"RetentionAction:{request.ActionType.Trim()}",
            EntityName = "RetentionAction",
            EntityId = request.CustomerId?.ToString(),
            Details = details.Length > 1950 ? details[..1950] : details,
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SimpleRetentionLogDto>> GetHistoryAsync(CancellationToken ct = default)
    {
        var logs = await _db.TenantAuditLogs.AsNoTracking()
            .Where(l => l.EntityName == "RetentionAction" || l.Action.StartsWith("RetentionAction:"))
            .OrderByDescending(l => l.OccurredAt)
            .Take(50)
            .ToListAsync(ct);

        return logs.Select(l => new SimpleRetentionLogDto
        {
            Id = l.Id,
            OccurredAt = l.OccurredAt,
            ActorEmail = l.ActorEmail ?? "Management",
            ActionType = l.Action.StartsWith("RetentionAction:")
                ? l.Action.Substring("RetentionAction:".Length)
                : l.Action,
            Details = l.Details ?? string.Empty
        }).ToList();
    }
}
