using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.BusinessIntelligence;

public interface IKpiService
{
    Task<KpiSummaryDto> GetKpisAsync(BiFilterQueryDto filter, CancellationToken ct = default);
}

public sealed class KpiService : IKpiService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;

    public KpiService(TenantDbContext db, ITenantContext ctx)
    {
        _db = db;
        _ctx = ctx;
    }

    public async Task<KpiSummaryDto> GetKpisAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = NormalizeRange(filter);
        var duration = end - start;
        var prevStart = start - duration;
        var prevEnd = start;

        var paymentsQuery = _db.Payments.AsNoTracking().Where(p => p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial);
        var jobsQuery = _db.RepairJobs.AsNoTracking();
        var customersQuery = _db.Customers.AsNoTracking();

        if (_ctx.AuthorizedBranchIds.Count > 0)
        {
            paymentsQuery = paymentsQuery.Where(p => _ctx.AuthorizedBranchIds.Contains(p.BranchId));
            jobsQuery = jobsQuery.Where(j => _ctx.AuthorizedBranchIds.Contains(j.BranchId));
            customersQuery = customersQuery.Where(c => _ctx.AuthorizedBranchIds.Contains(c.BranchId));
        }

        if (filter.BranchId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.BranchId == filter.BranchId.Value);
            jobsQuery = jobsQuery.Where(j => j.BranchId == filter.BranchId.Value);
            customersQuery = customersQuery.Where(c => c.BranchId == filter.BranchId.Value);
        }

        var totalRevenue = await paymentsQuery
            .Where(p => p.PaidAt >= start && p.PaidAt <= end)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

        var prevRevenue = await paymentsQuery
            .Where(p => p.PaidAt >= prevStart && p.PaidAt < prevEnd)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

        var periodJobs = await jobsQuery
            .Where(j => j.CreatedAt >= start && j.CreatedAt <= end)
            .Select(j => new { j.Id, j.Status, j.TotalCost, j.StartedAt, j.CreatedAt, j.CompletedAt })
            .ToListAsync(ct);

        var totalJobs = periodJobs.Count;
        var completedJobs = periodJobs.Where(j => j.Status == RepairJobStatus.Completed).ToList();
        var eligibleJobs = periodJobs.Count(j => j.Status != RepairJobStatus.Cancelled);
        var completionRate = eligibleJobs > 0 ? Math.Round((double)completedJobs.Count / eligibleJobs * 100.0, 1) : 0.0;

        var avgTurnaround = completedJobs.Count > 0
            ? Math.Round(completedJobs.Average(j => ((j.CompletedAt ?? j.CreatedAt) - (j.StartedAt ?? j.CreatedAt)).TotalHours), 1)
            : 0.0;

        // Outstanding balance on non-cancelled jobs in period
        var jobIds = periodJobs.Where(j => j.Status != RepairJobStatus.Cancelled).Select(j => j.Id).ToList();
        var paidByJob = await paymentsQuery
            .Where(p => jobIds.Contains(p.RepairJobId))
            .GroupBy(p => p.RepairJobId)
            .Select(g => new { JobId = g.Key, Paid = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.JobId, x => x.Paid, ct);

        decimal outstanding = 0m;
        foreach (var j in periodJobs.Where(j => j.Status != RepairJobStatus.Cancelled))
        {
            var paid = paidByJob.TryGetValue(j.Id, out var amt) ? amt : 0m;
            if (j.TotalCost > paid) outstanding += (j.TotalCost - paid);
        }

        var newCustomers = await customersQuery.CountAsync(c => c.CreatedAt >= start && c.CreatedAt <= end, ct);
        var activeJobs = await jobsQuery.CountAsync(
            j => j.Status != RepairJobStatus.Completed && j.Status != RepairJobStatus.Cancelled, ct);

        return new KpiSummaryDto
        {
            StartDate = start,
            EndDate = end,
            TotalRevenue = totalRevenue,
            PreviousPeriodRevenue = prevRevenue,
            TotalRepairJobs = totalJobs,
            CompletedRepairJobs = completedJobs.Count,
            RepairCompletionRatePercent = completionRate,
            AverageTurnaroundHours = Math.Max(0, avgTurnaround),
            OutstandingPayments = outstanding,
            NewCustomers = newCustomers,
            ActiveRepairJobs = activeJobs
        };
    }

    public static (DateTime Start, DateTime End) NormalizeRange(BiFilterQueryDto filter)
    {
        var end = (filter.EndDate ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1);
        var start = (filter.StartDate ?? DateTime.UtcNow.AddMonths(-6)).Date;
        if (start > end) start = end.AddMonths(-1);
        return (start, end);
    }
}
