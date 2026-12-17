using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.BusinessIntelligence;

public interface IChartService
{
    Task<BiChartResponseDto> GetRevenueTrendAsync(BiFilterQueryDto filter, CancellationToken ct = default);
    Task<BiChartResponseDto> GetRepairJobsByStatusAsync(BiFilterQueryDto filter, CancellationToken ct = default);
    Task<BiChartResponseDto> GetRevenueByBranchAsync(BiFilterQueryDto filter, CancellationToken ct = default);
    Task<BiChartResponseDto> GetRevenueByServiceCategoryAsync(BiFilterQueryDto filter, CancellationToken ct = default);
    Task<BiChartResponseDto> GetMechanicWorkloadAsync(BiFilterQueryDto filter, CancellationToken ct = default);
    Task<BiChartResponseDto> GetCustomerAcquisitionAndRetentionAsync(BiFilterQueryDto filter, CancellationToken ct = default);
}

public sealed class ChartService : IChartService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;

    public ChartService(TenantDbContext db, ITenantContext ctx)
    {
        _db = db;
        _ctx = ctx;
    }

    // Graph 1 — Revenue Trend (Line Chart)
    public async Task<BiChartResponseDto> GetRevenueTrendAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var q = _db.Payments.AsNoTracking().Where(p => p.Status == PaymentStatus.Completed && p.PaidAt >= start && p.PaidAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(p => _ctx.AuthorizedBranchIds.Contains(p.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(p => p.BranchId == filter.BranchId.Value);

        var payments = await q.Select(p => new { p.PaidAt, p.Amount }).ToListAsync(ct);

        var period = (filter.Period ?? "monthly").ToLowerInvariant();
        var grouped = payments
            .GroupBy(p => period switch
            {
                "daily" => p.PaidAt.ToString("yyyy-MM-dd"),
                "weekly" => $"{p.PaidAt.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(p.PaidAt):D2}",
                "yearly" => p.PaidAt.ToString("yyyy"),
                _ => p.PaidAt.ToString("yyyy-MM")
            })
            .OrderBy(g => g.Key)
            .Select(g => new ChartPointDto
            {
                Label = period == "daily" && DateTime.TryParse(g.Key, out var dt) ? dt.ToString("MMM dd") : g.Key,
                Value = g.Sum(x => x.Amount)
            })
            .ToList();

        return new BiChartResponseDto
        {
            Title = "Sales Performance (Revenue Trend)",
            Subtitle = $"Completed customer payments ({period})",
            PrimarySeriesName = "Sales Revenue (₱)",
            Points = grouped
        };
    }

    // Graph 2 — Repair Jobs by Status (Doughnut Chart)
    public async Task<BiChartResponseDto> GetRepairJobsByStatusAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var q = _db.RepairJobs.AsNoTracking().Where(j => j.CreatedAt >= start && j.CreatedAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(j => _ctx.AuthorizedBranchIds.Contains(j.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(j => j.BranchId == filter.BranchId.Value);

        var counts = await q.GroupBy(j => j.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var total = counts.Sum(x => x.Count);
        var points = counts
            .OrderByDescending(x => x.Count)
            .Select(x => new ChartPointDto
            {
                Label = x.Status.ToString(),
                Value = x.Count,
                Percentage = total > 0 ? Math.Round((double)x.Count / total * 100.0, 1) : 0
            }).ToList();

        return new BiChartResponseDto
        {
            Title = "Repair Jobs by Status",
            Subtitle = $"Distribution across {total} repair job(s)",
            PrimarySeriesName = "Jobs",
            Points = points
        };
    }

    // Graph 3 — Revenue by Branch (Bar Chart; single-branch falls back to Payment Method breakdown)
    public async Task<BiChartResponseDto> GetRevenueByBranchAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var branchCount = await _db.Branches.AsNoTracking().CountAsync(ct);

        var q = _db.Payments.Include(p => p.Branch).AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Completed && p.PaidAt >= start && p.PaidAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(p => _ctx.AuthorizedBranchIds.Contains(p.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(p => p.BranchId == filter.BranchId.Value);

        if (branchCount <= 1 || filter.BranchId.HasValue)
        {
            var byMethod = await q.GroupBy(p => p.PaymentMethod)
                .Select(g => new ChartPointDto { Label = g.Key.ToString(), Value = g.Sum(x => x.Amount) })
                .OrderByDescending(x => x.Value)
                .ToListAsync(ct);

            return new BiChartResponseDto
            {
                Title = "Revenue by Payment Method",
                Subtitle = "Single-branch workspace breakdown",
                PrimarySeriesName = "Revenue (₱)",
                IsSingleBranchFallback = true,
                Points = byMethod
            };
        }

        var byBranch = await q.GroupBy(p => p.Branch.Name)
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Value)
            .ToListAsync(ct);

        return new BiChartResponseDto
        {
            Title = "Branch Performance (Revenue by Branch)",
            Subtitle = "Sales & financial performance comparison across branches",
            PrimarySeriesName = "Branch Revenue (₱)",
            Points = byBranch
        };
    }

    // Graph 4 — Revenue by Repair Service Category (Bar Chart)
    public async Task<BiChartResponseDto> GetRevenueByServiceCategoryAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var q = _db.RepairJobServices.Include(s => s.RepairJob).AsNoTracking()
            .Where(s => s.RepairJob.Status != RepairJobStatus.Cancelled && s.CreatedAt >= start && s.CreatedAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(s => _ctx.AuthorizedBranchIds.Contains(s.RepairJob.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(s => s.RepairJob.BranchId == filter.BranchId.Value);

        var points = await q.GroupBy(s => s.ServiceCategory)
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Sum(x => x.LineTotal) })
            .OrderByDescending(x => x.Value)
            .ToListAsync(ct);

        return new BiChartResponseDto
        {
            Title = "Sales by Service Category",
            Subtitle = "Top revenue-generating repair service categories",
            PrimarySeriesName = "Service Sales (₱)",
            Points = points
        };
    }

    // Graph 5 — Mechanic Workload and Productivity (Grouped Bar Chart: Assigned vs Completed Job Counts)
    public async Task<BiChartResponseDto> GetMechanicWorkloadAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var q = _db.RepairJobAssignments
            .Include(a => a.MechanicEmployee)
            .Include(a => a.RepairJob)
            .AsNoTracking()
            .Where(a => a.AssignedAt >= start && a.AssignedAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(a => _ctx.AuthorizedBranchIds.Contains(a.RepairJob.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(a => a.RepairJob.BranchId == filter.BranchId.Value);

        var raw = await q.Select(a => new
        {
            MechanicName = (a.MechanicEmployee.FirstName + " " + a.MechanicEmployee.LastName).Trim(),
            IsCompleted = a.RepairJob.Status == RepairJobStatus.Completed
        }).ToListAsync(ct);

        var points = raw.GroupBy(x => x.MechanicName)
            .Select(g => new ChartPointDto
            {
                Label = g.Key,
                Value = g.Count(),
                SecondaryValue = g.Count(x => x.IsCompleted)
            })
            .OrderByDescending(x => x.Value)
            .ToList();

        return new BiChartResponseDto
        {
            Title = "Mechanic Performance (Assigned vs. Completed)",
            Subtitle = "Tracks assigned vs. completed repair jobs per mechanic",
            PrimarySeriesName = "Assigned Jobs",
            SecondarySeriesName = "Completed Jobs",
            Points = points
        };
    }

    // Graph 6 — Customer Acquisition and Retention Trend (Dual-Series Line Chart)
    public async Task<BiChartResponseDto> GetCustomerAcquisitionAndRetentionAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var jobsQuery = _db.RepairJobs.AsNoTracking().Where(j => j.Status != RepairJobStatus.Cancelled);

        if (_ctx.AuthorizedBranchIds.Count > 0) jobsQuery = jobsQuery.Where(j => _ctx.AuthorizedBranchIds.Contains(j.BranchId));
        if (filter.BranchId.HasValue) jobsQuery = jobsQuery.Where(j => j.BranchId == filter.BranchId.Value);

        var allJobs = await jobsQuery.Select(j => new { j.CustomerId, j.CreatedAt }).ToListAsync(ct);

        // First visit date per customer defines New vs Returning (distinct customers per month)
        var firstVisitByCustomer = allJobs
            .GroupBy(j => j.CustomerId)
            .ToDictionary(g => g.Key, g => g.Min(x => x.CreatedAt));

        var periodJobs = allJobs.Where(j => j.CreatedAt >= start && j.CreatedAt <= end).ToList();

        var points = periodJobs
            .GroupBy(j => j.CreatedAt.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var monthStart = DateTime.ParseExact(g.Key + "-01", "yyyy-MM-dd", null);
                var distinctCustomers = g.Select(x => x.CustomerId).Distinct().ToList();
                var newCount = distinctCustomers.Count(cid => firstVisitByCustomer[cid] >= monthStart);
                var returningCount = distinctCustomers.Count(cid => firstVisitByCustomer[cid] < monthStart);

                return new ChartPointDto
                {
                    Label = g.Key,
                    Value = newCount,
                    SecondaryValue = returningCount
                };
            }).ToList();

        return new BiChartResponseDto
        {
            Title = "Customer Acquisition & Retention",
            Subtitle = "Distinct new vs. returning customers per month",
            PrimarySeriesName = "New Customers",
            SecondarySeriesName = "Returning Customers",
            Points = points
        };
    }
}
