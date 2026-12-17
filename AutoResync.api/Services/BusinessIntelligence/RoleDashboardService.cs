using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Common;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.BusinessIntelligence;

public interface IRoleDashboardService
{
    Task<RoleDashboardResponseDto> GetDashboardAsync(
        BiFilterQueryDto filter,
        IReadOnlyList<string> roles,
        CancellationToken ct = default);
}

/// <summary>
/// Builds a role-scoped Dashboard containing only the KPIs and analytical charts
/// appropriate for the authenticated user's role (Owner sees overall business metrics;
/// Receptionist and Mechanic never receive unauthorized financial totals).
/// </summary>
public sealed class RoleDashboardService : IRoleDashboardService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;
    private readonly IKpiService _kpiService;
    private readonly IChartService _chartService;

    public RoleDashboardService(
        TenantDbContext db,
        ITenantContext ctx,
        IKpiService kpiService,
        IChartService chartService)
    {
        _db = db;
        _ctx = ctx;
        _kpiService = kpiService;
        _chartService = chartService;
    }

    public async Task<RoleDashboardResponseDto> GetDashboardAsync(
        BiFilterQueryDto filter,
        IReadOnlyList<string> roles,
        CancellationToken ct = default)
    {
        var roleSet = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);

        if (roleSet.Contains(SystemRoles.Owner))
            return await BuildOwnerDashboardAsync(filter, ct);

        if (roleSet.Contains(SystemRoles.Manager))
            return await BuildManagerDashboardAsync(filter, ct);

        if (roleSet.Contains(SystemRoles.Receptionist))
            return await BuildReceptionistDashboardAsync(filter, ct);

        return await BuildMechanicDashboardAsync(filter, ct);
    }

    private async Task<RoleDashboardResponseDto> BuildOwnerDashboardAsync(BiFilterQueryDto filter, CancellationToken ct)
    {
        var kpi = await _kpiService.GetKpisAsync(filter, ct);
        var periodLabel = $"{kpi.StartDate:MMM d} – {kpi.EndDate:MMM d, yyyy}";

        var g1 = await _chartService.GetRevenueTrendAsync(filter, ct);
        var g2 = await _chartService.GetRepairJobsByStatusAsync(filter, ct);
        var g3 = await _chartService.GetRevenueByBranchAsync(filter, ct);
        var g4 = await _chartService.GetRevenueByServiceCategoryAsync(filter, ct);
        var g5 = await _chartService.GetMechanicWorkloadAsync(filter, ct);
        var g6 = await _chartService.GetCustomerAcquisitionAndRetentionAsync(filter, ct);

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Owner,
            Title = "Executive Dashboard",
            Subtitle = "Overall company KPIs and six core Business Intelligence graphs across all branches.",
            CanFilterByBranch = true,
            Kpis = new[]
            {
                new DashboardKpiCardDto { Title = "Total Revenue", Value = $"₱{kpi.TotalRevenue:N2}", Subtitle = $"Prev period: ₱{kpi.PreviousPeriodRevenue:N2}", Accent = "Primary" },
                new DashboardKpiCardDto { Title = "Total Repair Jobs", Value = kpi.TotalRepairJobs.ToString("N0"), Subtitle = periodLabel, Accent = "Primary" },
                new DashboardKpiCardDto { Title = "Completed Jobs", Value = kpi.CompletedRepairJobs.ToString("N0"), Subtitle = $"Completion Rate: {kpi.RepairCompletionRatePercent:0.#}%", Accent = "Success" },
                new DashboardKpiCardDto { Title = "Avg Turnaround", Value = $"{kpi.AverageTurnaroundHours:0.#} hrs", Subtitle = "Start to completion", Accent = "Warning" },
                new DashboardKpiCardDto { Title = "Outstanding Payments", Value = $"₱{kpi.OutstandingPayments:N2}", Subtitle = "Eligible unpaid balances", Accent = "Danger" },
                new DashboardKpiCardDto { Title = "New Customers", Value = kpi.NewCustomers.ToString("N0"), Subtitle = $"Active Jobs: {kpi.ActiveRepairJobs}", Accent = "Success" }
            },
            Charts = new[]
            {
                new DashboardChartItemDto { ChartType = "Line", Data = g1 },
                new DashboardChartItemDto { ChartType = "Doughnut", Data = g2 },
                new DashboardChartItemDto { ChartType = "Column", Data = g3 },
                new DashboardChartItemDto { ChartType = "Bar", Data = g4 },
                new DashboardChartItemDto { ChartType = "Column", Data = g5 },
                new DashboardChartItemDto { ChartType = "Line", Data = g6 }
            }
        };
    }

    private async Task<RoleDashboardResponseDto> BuildManagerDashboardAsync(BiFilterQueryDto filter, CancellationToken ct)
    {
        var kpi = await _kpiService.GetKpisAsync(filter, ct);
        var periodLabel = $"{kpi.StartDate:MMM d} – {kpi.EndDate:MMM d, yyyy}";

        var g1 = await _chartService.GetRevenueTrendAsync(filter, ct);
        var g2 = await _chartService.GetRepairJobsByStatusAsync(filter, ct);
        var g4 = await _chartService.GetRevenueByServiceCategoryAsync(filter, ct);
        var g5 = await _chartService.GetMechanicWorkloadAsync(filter, ct);
        var g6 = await _chartService.GetCustomerAcquisitionAndRetentionAsync(filter, ct);

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Manager,
            Title = "Branch Operations Dashboard",
            Subtitle = "Branch repair performance, mechanic workload, service revenue, and customer trends.",
            CanFilterByBranch = _ctx.AuthorizedBranchIds.Count != 1,
            Kpis = new[]
            {
                new DashboardKpiCardDto { Title = "Branch Revenue", Value = $"₱{kpi.TotalRevenue:N2}", Subtitle = $"Prev period: ₱{kpi.PreviousPeriodRevenue:N2}", Accent = "Primary" },
                new DashboardKpiCardDto { Title = "Active Repair Jobs", Value = kpi.ActiveRepairJobs.ToString("N0"), Subtitle = $"Total in period: {kpi.TotalRepairJobs}", Accent = "Primary" },
                new DashboardKpiCardDto { Title = "Completed Jobs", Value = kpi.CompletedRepairJobs.ToString("N0"), Subtitle = $"Completion Rate: {kpi.RepairCompletionRatePercent:0.#}%", Accent = "Success" },
                new DashboardKpiCardDto { Title = "Avg Turnaround", Value = $"{kpi.AverageTurnaroundHours:0.#} hrs", Subtitle = periodLabel, Accent = "Warning" },
                new DashboardKpiCardDto { Title = "Outstanding Balances", Value = $"₱{kpi.OutstandingPayments:N2}", Subtitle = "Unpaid repair jobs", Accent = "Danger" }
            },
            Charts = new[]
            {
                new DashboardChartItemDto { ChartType = "Line", Data = g1 },
                new DashboardChartItemDto { ChartType = "Doughnut", Data = g2 },
                new DashboardChartItemDto { ChartType = "Bar", Data = g4 },
                new DashboardChartItemDto { ChartType = "Column", Data = g5 },
                new DashboardChartItemDto { ChartType = "Line", Data = g6 }
            }
        };
    }

    private async Task<RoleDashboardResponseDto> BuildReceptionistDashboardAsync(BiFilterQueryDto filter, CancellationToken ct)
    {
        var kpi = await _kpiService.GetKpisAsync(filter, ct);
        var (start, end) = KpiService.NormalizeRange(filter);

        var inquiriesQuery = _db.CustomerInquiries.AsNoTracking()
            .Where(i => i.Status == InquiryStatus.New || i.Status == InquiryStatus.InProgress);
        if (_ctx.AuthorizedBranchIds.Count > 0)
            inquiriesQuery = inquiriesQuery.Where(i => _ctx.AuthorizedBranchIds.Contains(i.BranchId));
        var openInquiries = await inquiriesQuery.CountAsync(ct);

        var g2 = await _chartService.GetRepairJobsByStatusAsync(filter, ct);
        var g6 = await _chartService.GetCustomerAcquisitionAndRetentionAsync(filter, ct);

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Receptionist,
            Title = "Front Desk Dashboard",
            Subtitle = "Active repair job statuses, customer intake, open inquiries, and unpaid customer balances.",
            CanFilterByBranch = false,
            Kpis = new[]
            {
                new DashboardKpiCardDto { Title = "Active Repair Jobs", Value = kpi.ActiveRepairJobs.ToString("N0"), Subtitle = "Currently in shop", Accent = "Primary" },
                new DashboardKpiCardDto { Title = "Open Inquiries", Value = openInquiries.ToString("N0"), Subtitle = "New & In Progress", Accent = "Warning" },
                new DashboardKpiCardDto { Title = "New Customers", Value = kpi.NewCustomers.ToString("N0"), Subtitle = $"{start:MMM d} – {end:MMM d}", Accent = "Success" },
                new DashboardKpiCardDto { Title = "Unpaid Balances", Value = $"₱{kpi.OutstandingPayments:N2}", Subtitle = "Awaiting customer payment", Accent = "Danger" }
            },
            Charts = new[]
            {
                new DashboardChartItemDto { ChartType = "Doughnut", Data = g2 },
                new DashboardChartItemDto { ChartType = "Line", Data = g6 }
            }
        };
    }

    private async Task<RoleDashboardResponseDto> BuildMechanicDashboardAsync(BiFilterQueryDto filter, CancellationToken ct)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var employee = await _db.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == _ctx.UserId, ct);

        var employeeId = employee?.Id ?? -1;

        var myAssignments = await _db.RepairJobAssignments
            .Include(a => a.RepairJob)
            .AsNoTracking()
            .Where(a => a.MechanicEmployeeId == employeeId && a.AssignedAt >= start && a.AssignedAt <= end)
            .ToListAsync(ct);

        var activeCount = myAssignments.Count(a => a.IsCurrent &&
            a.RepairJob.Status != RepairJobStatus.Completed && a.RepairJob.Status != RepairJobStatus.Cancelled);
        var completedJobs = myAssignments.Where(a => a.RepairJob.Status == RepairJobStatus.Completed).ToList();
        var avgHours = completedJobs.Count > 0
            ? Math.Round(completedJobs.Average(a => ((a.RepairJob.CompletedAt ?? a.RepairJob.CreatedAt) - (a.RepairJob.StartedAt ?? a.RepairJob.CreatedAt)).TotalHours), 1)
            : 0.0;

        var pendingTools = await _db.EquipmentRequests.AsNoTracking()
            .CountAsync(r => r.RequestedByEmployeeId == employeeId &&
                (r.Status == EquipmentRequestStatus.Pending || r.Status == EquipmentRequestStatus.CheckedOut), ct);

        var totalMyJobs = myAssignments.Count;
        var statusPoints = myAssignments
            .GroupBy(a => a.RepairJob.Status)
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartPointDto
            {
                Label = g.Key.ToString(),
                Value = g.Count(),
                Percentage = totalMyJobs > 0 ? Math.Round((double)g.Count() / totalMyJobs * 100.0, 1) : 0
            }).ToList();

        var monthlyPoints = myAssignments
            .GroupBy(a => a.AssignedAt.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new ChartPointDto
            {
                Label = g.Key,
                Value = g.Count(),
                SecondaryValue = g.Count(x => x.RepairJob.Status == RepairJobStatus.Completed)
            }).ToList();

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Mechanic,
            Title = "Mechanic Workbench Dashboard",
            Subtitle = "Your assigned repair jobs, completion progress, turnaround time, and tool requests.",
            CanFilterByBranch = false,
            Kpis = new[]
            {
                new DashboardKpiCardDto { Title = "My Active Jobs", Value = activeCount.ToString("N0"), Subtitle = "Currently assigned to you", Accent = "Primary" },
                new DashboardKpiCardDto { Title = "My Completed Jobs", Value = completedJobs.Count.ToString("N0"), Subtitle = $"{start:MMM d} – {end:MMM d}", Accent = "Success" },
                new DashboardKpiCardDto { Title = "Avg Turnaround", Value = $"{Math.Max(0, avgHours):0.#} hrs", Subtitle = "Your completed jobs", Accent = "Warning" },
                new DashboardKpiCardDto { Title = "Active Tool Requests", Value = pendingTools.ToString("N0"), Subtitle = "Pending or checked out", Accent = "Primary" }
            },
            Charts = new[]
            {
                new DashboardChartItemDto
                {
                    ChartType = "Doughnut",
                    Data = new BiChartResponseDto
                    {
                        Title = "My Repair Jobs by Status",
                        Subtitle = $"Distribution across your {totalMyJobs} assigned job(s)",
                        PrimarySeriesName = "Jobs",
                        Points = statusPoints
                    }
                },
                new DashboardChartItemDto
                {
                    ChartType = "Column",
                    Data = new BiChartResponseDto
                    {
                        Title = "My Monthly Job Progress",
                        Subtitle = "Assigned vs. completed jobs by month",
                        PrimarySeriesName = "Assigned",
                        SecondarySeriesName = "Completed",
                        Points = monthlyPoints
                    }
                }
            }
        };
    }
}
