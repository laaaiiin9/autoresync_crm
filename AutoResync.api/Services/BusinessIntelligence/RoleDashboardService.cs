using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Common;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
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
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _ctx;
    private readonly IKpiService _kpiService;
    private readonly IChartService _chartService;

    public RoleDashboardService(
        TenantDbContext db,
        PlatformDbContext platformDb,
        ITenantContext ctx,
        IKpiService kpiService,
        IChartService chartService)
    {
        _db = db;
        _platformDb = platformDb;
        _ctx = ctx;
        _kpiService = kpiService;
        _chartService = chartService;
    }

    private async Task<string> ResolvePlanCodeAsync(CancellationToken ct)
    {
        if (!_ctx.TenantId.HasValue) return "ENTERPRISE";
        var latestSub = await _platformDb.Subscriptions
            .Include(s => s.SubscriptionPlan)
            .AsNoTracking()
            .Where(s => s.TenantId == _ctx.TenantId.Value && !s.IsDeleted)
            .OrderByDescending(s => s.EndDate)
            .ThenByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct);

        var code = latestSub?.SubscriptionPlan?.Code?.Trim().ToUpperInvariant() ?? "STARTER";
        var name = latestSub?.SubscriptionPlan?.Name?.Trim() ?? string.Empty;
        if (code == "ENTERPRISE" || name.Contains("Enterprise", StringComparison.OrdinalIgnoreCase)) return "ENTERPRISE";
        if (code == "PRO" || name.Contains("Professional", StringComparison.OrdinalIgnoreCase)) return "PRO";
        return "STARTER";
    }

    public async Task<RoleDashboardResponseDto> GetDashboardAsync(
        BiFilterQueryDto filter,
        IReadOnlyList<string> roles,
        CancellationToken ct = default)
    {
        var roleSet = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);
        var planCode = await ResolvePlanCodeAsync(ct);

        RoleDashboardResponseDto result;
        if (roleSet.Contains(SystemRoles.Owner))
            result = await BuildOwnerDashboardAsync(filter, ct);
        else if (roleSet.Contains(SystemRoles.Manager))
            result = await BuildManagerDashboardAsync(filter, ct);
        else if (roleSet.Contains(SystemRoles.Receptionist))
            result = await BuildReceptionistDashboardAsync(filter, ct);
        else
            result = await BuildMechanicDashboardAsync(filter, ct);

        // Apply Subscription Plan Analytics Tier:
        // Starter = Simple Analytics (max 4 KPIs, 2 core charts, no multi-branch filter, no loyalty/promo actions)
        // Professional = Standard Analytics (all KPIs, max 4 charts)
        // Enterprise = Full Analytics (all KPIs, all 6 charts)
        bool canManagePromotions = planCode != "STARTER" &&
            (roleSet.Contains(SystemRoles.Owner) || roleSet.Contains(SystemRoles.Manager));

        if (!canManagePromotions)
        {
            foreach (var k in result.Kpis)
            {
                k.Recommendations = k.Recommendations
                    .Where(r => r.ActionKey != "CreateLoyalty" && r.ActionKey != "CreateDiscount" && r.ActionKey != "OpenRetention")
                    .ToList();
            }
            foreach (var c in result.Charts)
            {
                if (c.Data != null)
                {
                    c.Data.Recommendations = c.Data.Recommendations
                        .Where(r => r.ActionKey != "CreateLoyalty" && r.ActionKey != "CreateDiscount" && r.ActionKey != "OpenRetention")
                        .ToList();
                }
            }
        }

        if (planCode == "STARTER")
        {
            result.CanFilterByBranch = false;
            result.Subtitle = "Simple Analytics (Starter Plan) — core KPIs and overview charts.";
            result.Kpis = result.Kpis.Take(4).ToList();
            result.Charts = result.Charts.Take(2).ToList();
        }
        else if (planCode == "PRO")
        {
            result.Subtitle = "Standard Analytics (Professional Plan) — multi-branch KPIs and operational charts.";
            result.Charts = result.Charts.Take(4).ToList();
        }

        return result;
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

        var revDeltaDesc = FormatRevenueChange(kpi.TotalRevenue, kpi.PreviousPeriodRevenue);
        bool revenueDeclined = kpi.TotalRevenue < kpi.PreviousPeriodRevenue || kpi.TotalRevenue <= 0m;
        decimal revDiff = kpi.TotalRevenue - kpi.PreviousPeriodRevenue;

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Owner,
            Title = "Executive Dashboard",
            Subtitle = "Overall company KPIs and six core Business Intelligence graphs across all branches.",
            CanFilterByBranch = true,
            Kpis = new[]
            {
                BuildRevenueKpiCard("Total Revenue", kpi, periodLabel, revDeltaDesc, revenueDeclined, revDiff),
                BuildRepairJobsKpiCard("Total Repair Jobs", kpi, periodLabel),
                BuildCompletedJobsKpiCard(kpi, periodLabel),
                BuildTurnaroundKpiCard(kpi, periodLabel),
                BuildOutstandingPaymentsKpiCard("Outstanding Payments", kpi, periodLabel),
                BuildNewCustomersKpiCard(kpi, periodLabel)
            },
            Charts = new[]
            {
                new DashboardChartItemDto { ChartType = "Area", Data = g1 },
                new DashboardChartItemDto { ChartType = "Doughnut", Data = g2 },
                new DashboardChartItemDto { ChartType = "Column", Data = g3 },
                new DashboardChartItemDto { ChartType = "Bar", Data = g4 },
                new DashboardChartItemDto { ChartType = "Combo", Data = g5 },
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

        var revDeltaDesc = FormatRevenueChange(kpi.TotalRevenue, kpi.PreviousPeriodRevenue);
        bool revenueDeclined = kpi.TotalRevenue < kpi.PreviousPeriodRevenue || kpi.TotalRevenue <= 0m;
        decimal revDiff = kpi.TotalRevenue - kpi.PreviousPeriodRevenue;

        return new RoleDashboardResponseDto
        {
            RoleScope = SystemRoles.Manager,
            Title = "Branch Operations Dashboard",
            Subtitle = "Branch repair performance, mechanic workload, service revenue, and customer trends.",
            CanFilterByBranch = _ctx.AuthorizedBranchIds.Count != 1,
            Kpis = new[]
            {
                BuildRevenueKpiCard("Branch Revenue", kpi, periodLabel, revDeltaDesc, revenueDeclined, revDiff),
                BuildRepairJobsKpiCard("Active Repair Jobs", kpi, periodLabel, focusActive: true),
                BuildCompletedJobsKpiCard(kpi, periodLabel),
                BuildTurnaroundKpiCard(kpi, periodLabel),
                BuildOutstandingPaymentsKpiCard("Outstanding Balances", kpi, periodLabel)
            },
            Charts = new[]
            {
                new DashboardChartItemDto { ChartType = "Area", Data = g1 },
                new DashboardChartItemDto { ChartType = "Doughnut", Data = g2 },
                new DashboardChartItemDto { ChartType = "Bar", Data = g4 },
                new DashboardChartItemDto { ChartType = "Combo", Data = g5 },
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
                        Subtitle = totalMyJobs > 0
                            ? $"Completed {completedJobs.Count:N0} of {totalMyJobs:N0} assigned jobs ({Math.Round((double)completedJobs.Count / totalMyJobs * 100.0, 1):0.#}% rate)."
                            : "No repair jobs assigned in the selected period.",
                        PrimarySeriesName = "Assigned",
                        SecondarySeriesName = "Completed",
                        Points = monthlyPoints
                    }
                }
            }
        };
    }

    private static DashboardKpiCardDto BuildRevenueKpiCard(
        string title,
        KpiSummaryDto kpi,
        string periodLabel,
        string revDeltaDesc,
        bool revenueDeclined,
        decimal revDiff)
    {
        var avgPerJob = kpi.CompletedRepairJobs > 0 ? kpi.TotalRevenue / kpi.CompletedRepairJobs : 0m;
        var recs = new List<BiRecommendedActionDto>();
        if (revenueDeclined)
        {
            recs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateDiscount",
                ButtonText = "Create Discount Campaign",
                RecommendationTitle = "Boost Sales Revenue with a Targeted Promotion",
                Rationale = kpi.PreviousPeriodRevenue > 0
                    ? $"Collected revenue (₱{kpi.TotalRevenue:N2}) is ₱{Math.Abs(revDiff):N2} lower than the previous equivalent period (₱{kpi.PreviousPeriodRevenue:N2}). A promotional discount helps drive new service bookings."
                    : "Launching a targeted service discount campaign encourages customer bookings and builds revenue momentum.",
                BiBasis = "Sales Performance (Revenue Trend)",
                BiFinding = $"{title}: ₱{kpi.TotalRevenue:N2} ({revDeltaDesc}; period {periodLabel}).",
                ExpectedOutcome = "Lift repair job bookings and recover revenue by 15%.",
                SuggestedName = "Seasonal Service Boost 10% Off",
                SuggestedPromoCode = "SALES10-" + DateTime.UtcNow.ToString("MMdd"),
                SuggestedDescription = "10% promotional discount triggered by Revenue KPI review.",
                DiscountType = "Percentage",
                SuggestedDiscountValue = 10m,
                SuggestedMinimumSpend = 1500m,
                TargetCustomerSegment = "All Customers"
            });
        }
        else
        {
            recs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateLoyalty",
                ButtonText = "Create Loyalty Program",
                RecommendationTitle = "Convert Revenue Growth into Long-Term Retention",
                Rationale = $"Revenue grew by ₱{revDiff:N2} vs. the previous period ({revDeltaDesc}). Rewarding paying customers with loyalty points encourages them to return for future maintenance.",
                BiBasis = "Sales Performance (Revenue Trend)",
                BiFinding = $"{title} reached ₱{kpi.TotalRevenue:N2} ({revDeltaDesc}).",
                ExpectedOutcome = "Retain high-spending customers through automatic points rewards.",
                SuggestedName = "AutoResync Service Rewards",
                SuggestedDescription = "Earn redeemable loyalty points on every completed repair payment.",
                SuggestedPointsPerUnit = 0.01m,
                SuggestedValuePerPoint = 1.00m,
                SuggestedMinRedeemPoints = 100
            });
        }
        recs.Add(new BiRecommendedActionDto
        {
            ActionKey = "OpenReport",
            ButtonText = "Review Sales Performance Report",
            RecommendationTitle = "Open Detailed Sales & Payment Report",
            Rationale = "Inspect every payment receipt, method, and subtotal contributing to this revenue total.",
            BiBasis = "Sales Performance (Revenue Trend)",
            TargetModuleOrReport = "revenue-summary"
        });

        return new DashboardKpiCardDto
        {
            Title = title,
            Value = $"₱{kpi.TotalRevenue:N2}",
            Subtitle = revDeltaDesc,
            Accent = "Primary",
            WhatItRepresents = "Total collected cash-in from Completed and Partial customer payments within the selected date range, compared directly against the preceding period of equal length.",
            CurrentAnalysis = $"Between {periodLabel}, collected revenue totaled ₱{kpi.TotalRevenue:N2} compared to ₱{kpi.PreviousPeriodRevenue:N2} in the prior period ({revDeltaDesc}).",
            Observations = new[]
            {
                $"Current Period Revenue: ₱{kpi.TotalRevenue:N2} vs. Previous Period: ₱{kpi.PreviousPeriodRevenue:N2} (Net difference: {(revDiff >= 0 ? "+" : "-")}₱{Math.Abs(revDiff):N2}).",
                $"Average Collected Revenue per Completed Job: ₱{avgPerJob:N2} ({kpi.CompletedRepairJobs:N0} completed job(s)).",
                $"Remaining Uncollected Balances: ₱{kpi.OutstandingPayments:N2}."
            },
            Recommendations = recs
        };
    }

    private static DashboardKpiCardDto BuildRepairJobsKpiCard(string title, KpiSummaryDto kpi, string periodLabel, bool focusActive = false)
    {
        return new DashboardKpiCardDto
        {
            Title = title,
            Value = (focusActive ? kpi.ActiveRepairJobs : kpi.TotalRepairJobs).ToString("N0"),
            Subtitle = focusActive
                ? $"In progress out of {kpi.TotalRepairJobs:N0} total jobs"
                : $"{kpi.ActiveRepairJobs:N0} active, {kpi.CompletedRepairJobs:N0} completed ({periodLabel})",
            Accent = "Primary",
            WhatItRepresents = focusActive
                ? "Counts repair jobs currently open in the shop (Pending, Assigned, In Progress, On Hold, or Awaiting Approval)."
                : "Total volume of customer vehicle repair orders created during the selected date range.",
            CurrentAnalysis = $"The shop logged {kpi.TotalRepairJobs:N0} total repair job(s) during {periodLabel}: {kpi.CompletedRepairJobs:N0} completed ({kpi.RepairCompletionRatePercent:0.#}%) and {kpi.ActiveRepairJobs:N0} currently active.",
            Observations = new[]
            {
                $"Total Jobs Logged: {kpi.TotalRepairJobs:N0} • Currently Active in Shop: {kpi.ActiveRepairJobs:N0}.",
                $"Completed Jobs: {kpi.CompletedRepairJobs:N0} ({kpi.RepairCompletionRatePercent:0.#}% completion rate).",
                $"Average Turnaround Time: {kpi.AverageTurnaroundHours:0.#} hours."
            },
            Recommendations = new[]
            {
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenModule",
                    ButtonText = "Open Repair Jobs",
                    RecommendationTitle = "Inspect Active Repair Orders",
                    Rationale = "Review mechanic assignments, remarks, and job progress on the Repair Jobs board.",
                    BiBasis = "Repair Volume & Workload",
                    TargetModuleOrReport = "RepairJobs"
                },
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Open Repair Summary Report",
                    RecommendationTitle = "Generate Detailed Repair Operations Report",
                    Rationale = "Export or review all repair orders and service line totals for this period.",
                    BiBasis = "Repair Volume & Workload",
                    TargetModuleOrReport = "repair-summary"
                }
            }
        };
    }

    private static DashboardKpiCardDto BuildCompletedJobsKpiCard(KpiSummaryDto kpi, string periodLabel)
    {
        var recs = new List<BiRecommendedActionDto>
        {
            new BiRecommendedActionDto
            {
                ActionKey = "OpenReport",
                ButtonText = "View Completed Jobs in Report",
                RecommendationTitle = "Audit Completed Repair Orders",
                Rationale = "Inspect completed repair job totals and mechanic productivity.",
                BiBasis = "Repair Volume & Workload",
                TargetModuleOrReport = "repair-summary"
            }
        };
        if (kpi.CompletedRepairJobs > 0)
        {
            recs.Insert(0, new BiRecommendedActionDto
            {
                ActionKey = "CreateLoyalty",
                ButtonText = "Create Post-Service Loyalty Program",
                RecommendationTitle = "Retain Customers from Completed Repairs",
                Rationale = $"With {kpi.CompletedRepairJobs:N0} completed jobs ({kpi.RepairCompletionRatePercent:0.#}% completion rate), enrolling satisfied customers in a points program drives repeat maintenance.",
                BiBasis = "Customer Retention Rate",
                BiFinding = $"{kpi.CompletedRepairJobs:N0} completed repair jobs ({kpi.RepairCompletionRatePercent:0.#}% completion rate) in {periodLabel}.",
                ExpectedOutcome = "Encourage repeat preventive maintenance visits from completed-job customers.",
                SuggestedName = "Complete Care Loyalty Rewards",
                SuggestedDescription = "Points earned on every settled repair job, redeemable on future visits.",
                SuggestedPointsPerUnit = 0.01m,
                SuggestedValuePerPoint = 1.00m,
                SuggestedMinRedeemPoints = 100
            });
        }

        return new DashboardKpiCardDto
        {
            Title = "Completed Jobs",
            Value = kpi.CompletedRepairJobs.ToString("N0"),
            Subtitle = $"{kpi.RepairCompletionRatePercent:0.#}% completion rate across {kpi.TotalRepairJobs:N0} jobs",
            Accent = "Success",
            WhatItRepresents = "Total repair orders finished and marked Completed within the selected period, along with the shop's overall completion percentage.",
            CurrentAnalysis = $"{kpi.CompletedRepairJobs:N0} out of {kpi.TotalRepairJobs:N0} repair job(s) reached Completed status ({kpi.RepairCompletionRatePercent:0.#}% completion rate) during {periodLabel}.",
            Observations = new[]
            {
                $"Completion Rate: {kpi.RepairCompletionRatePercent:0.#}% ({kpi.CompletedRepairJobs:N0} completed out of {kpi.TotalRepairJobs:N0} total).",
                $"Remaining Open / Active Jobs: {kpi.ActiveRepairJobs:N0}.",
                $"Average Completion Turnaround: {kpi.AverageTurnaroundHours:0.#} hours."
            },
            Recommendations = recs
        };
    }

    private static DashboardKpiCardDto BuildTurnaroundKpiCard(KpiSummaryDto kpi, string periodLabel)
    {
        bool slowTurnaround = kpi.AverageTurnaroundHours > 48.0;
        return new DashboardKpiCardDto
        {
            Title = "Avg Turnaround",
            Value = $"{kpi.AverageTurnaroundHours:0.#} hrs",
            Subtitle = kpi.CompletedRepairJobs > 0
                ? $"Avg repair time across {kpi.CompletedRepairJobs:N0} completed jobs"
                : "No completed jobs in this period",
            Accent = "Warning",
            WhatItRepresents = "Measures the average elapsed hours from when a repair job starts (or is logged) until it is marked Completed.",
            CurrentAnalysis = kpi.CompletedRepairJobs == 0
                ? "No completed repair jobs were recorded in this timeframe to compute turnaround duration."
                : $"Across {kpi.CompletedRepairJobs:N0} completed repair job(s), vehicles took an average of {kpi.AverageTurnaroundHours:0.#} hours ({Math.Round(kpi.AverageTurnaroundHours / 24.0, 1):0.#} days) to finish.",
            Observations = new[]
            {
                $"Average Turnaround Duration: {kpi.AverageTurnaroundHours:0.#} hours ({(slowTurnaround ? "Above 48-hr benchmark — check On-Hold / Awaiting-Approval delays" : "Within healthy 48-hr service benchmark")}).",
                $"Sample Size: {kpi.CompletedRepairJobs:N0} completed repair job(s) in {periodLabel}."
            },
            Recommendations = new[]
            {
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenModule",
                    ButtonText = "Inspect Bottlenecks in Repair Jobs",
                    RecommendationTitle = "Check Awaiting-Approval & On-Hold Jobs",
                    Rationale = "Review mechanic remarks on delayed jobs to speed up customer approvals and parts readiness.",
                    BiBasis = "Repair Volume & Workload",
                    TargetModuleOrReport = "RepairJobs"
                }
            }
        };
    }

    private static DashboardKpiCardDto BuildOutstandingPaymentsKpiCard(string title, KpiSummaryDto kpi, string periodLabel)
    {
        return new DashboardKpiCardDto
        {
            Title = title,
            Value = $"₱{kpi.OutstandingPayments:N2}",
            Subtitle = kpi.OutstandingPayments > 0 ? "Unpaid balances awaiting collection" : "All eligible repair jobs fully settled",
            Accent = "Danger",
            WhatItRepresents = "Total unpaid or partially paid remaining balances across non-cancelled repair jobs in the selected period.",
            CurrentAnalysis = kpi.OutstandingPayments > 0
                ? $"Customers currently owe ₱{kpi.OutstandingPayments:N2} in remaining unpaid balances compared to ₱{kpi.TotalRevenue:N2} already collected."
                : "All active and completed repair orders in this period have been paid in full (₱0.00 outstanding).",
            Observations = new[]
            {
                $"Total Outstanding Receivables: ₱{kpi.OutstandingPayments:N2}.",
                $"Collected Revenue in Same Period: ₱{kpi.TotalRevenue:N2}."
            },
            Recommendations = new[]
            {
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "View Outstanding Payments Report",
                    RecommendationTitle = "Inspect Unpaid & Partial-Balance Jobs",
                    Rationale = "Identify every customer and job number with an unpaid remaining balance.",
                    BiBasis = "Sales Performance (Revenue Trend)",
                    TargetModuleOrReport = "outstanding-payments"
                },
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenModule",
                    ButtonText = "Record Settlement in Payments",
                    RecommendationTitle = "Collect Remaining Customer Balances",
                    Rationale = "Open the Payments module to record partial or full balance settlements.",
                    BiBasis = "Sales Performance (Revenue Trend)",
                    TargetModuleOrReport = "Payments"
                }
            }
        };
    }

    private static DashboardKpiCardDto BuildNewCustomersKpiCard(KpiSummaryDto kpi, string periodLabel)
    {
        return new DashboardKpiCardDto
        {
            Title = "New Customers",
            Value = kpi.NewCustomers.ToString("N0"),
            Subtitle = $"Acquired in period • {kpi.ActiveRepairJobs:N0} active shop jobs",
            Accent = "Success",
            WhatItRepresents = "Number of newly registered customer profiles created during the selected date range.",
            CurrentAnalysis = $"The shop onboarded {kpi.NewCustomers:N0} new customer(s) during {periodLabel}, while handling {kpi.TotalRepairJobs:N0} total repair job(s).",
            Observations = new[]
            {
                $"Newly Registered Customers: {kpi.NewCustomers:N0} in {periodLabel}.",
                $"Active Repair Jobs in Progress: {kpi.ActiveRepairJobs:N0}."
            },
            Recommendations = new[]
            {
                new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = "Create Second-Visit Welcome Promo",
                    RecommendationTitle = "Convert First-Time Customers into Returning Clients",
                    Rationale = kpi.NewCustomers > 0
                        ? $"You acquired {kpi.NewCustomers:N0} new customer(s) in this period. A targeted welcome/returning discount encourages them to come back for their 2nd visit."
                        : "A first-time customer welcome offer helps attract new vehicle owners to your shop.",
                    BiBasis = "Customer Retention Rate",
                    BiFinding = $"{kpi.NewCustomers:N0} new customer(s) acquired during {periodLabel}.",
                    ExpectedOutcome = "Convert newly acquired customers into repeat multi-visit clients.",
                    SuggestedName = kpi.NewCustomers > 0 ? "Next-Visit Welcome Back 10% Off" : "First-Time Customer 10% Welcome",
                    SuggestedPromoCode = "WELCOME10-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = "10% promotional offer to convert newly acquired customers into repeat clients.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = 10m,
                    TargetCustomerSegment = kpi.NewCustomers > 0 ? "All Customers" : "First-Time Customers"
                },
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "View Customer History Report",
                    RecommendationTitle = "Review Customer Visit & Spend History",
                    Rationale = "Inspect customer visit frequency, vehicles, and total spend.",
                    BiBasis = "Customer Retention Rate",
                    TargetModuleOrReport = "customer-history"
                }
            }
        };
    }

    private static string FormatRevenueChange(decimal current, decimal previous)
    {
        if (previous <= 0 && current <= 0)
            return "No revenue recorded in current or previous period";
        if (previous <= 0)
            return $"▲ New revenue vs. ₱0 in previous period";
        var pct = Math.Round((double)((current - previous) / previous) * 100.0, 1);
        var arrow = pct >= 0 ? "▲" : "▼";
        return $"{arrow} {(pct >= 0 ? "+" : "")}{pct:0.#}% vs. prev period (₱{previous:N0})";
    }
}
