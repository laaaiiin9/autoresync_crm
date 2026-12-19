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
        var q = _db.Payments.AsNoTracking().Where(p => (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) && p.PaidAt >= start && p.PaidAt <= end);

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
                Label = period == "daily" && DateTime.TryParse(g.Key, out var dt)
                    ? dt.ToString("MMM dd")
                    : (period == "monthly" && DateTime.TryParseExact(g.Key + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var mdt)
                        ? mdt.ToString("MMM yyyy")
                        : g.Key),
                Value = g.Sum(x => x.Amount)
            })
            .ToList();

        var totalRev = grouped.Sum(x => x.Value);
        var avgRev = grouped.Count > 0 ? totalRev / grouped.Count : 0m;
        var observations = new List<string>();
        var recs = new List<BiRecommendedActionDto>();

        string insight;
        string currentAnalysis;
        if (grouped.Count == 0)
        {
            insight = $"No recorded payments ({period}) in the selected date range.";
            currentAnalysis = $"Zero completed or partial customer payments were recorded between {start:MMMM dd, yyyy} and {end:MMMM dd, yyyy}.";
            observations.Add("No revenue cash-in transactions occurred during the selected timeframe.");
            observations.Add("Verify whether completed repair jobs still have unsettled balances awaiting collection.");
            recs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateDiscount",
                ButtonText = "Create Service Discount Campaign",
                RecommendationTitle = "Stimulate Customer Bookings with an Introductory Offer",
                Rationale = "Because recorded revenue is ₱0 in this period, launching a time-limited discount promotion can attract bookings and convert pending inquiries.",
                BiBasis = "Sales Performance (Revenue Trend)",
                BiFinding = $"₱0.00 recorded sales revenue across {start:MMM dd, yyyy} – {end:MMM dd, yyyy}.",
                ExpectedOutcome = "Generate new paid repair jobs and restore positive cash flow within 30 days.",
                SuggestedName = "Shop Service Stimulus 10% Off",
                SuggestedPromoCode = "BOOST-" + DateTime.UtcNow.ToString("MMdd"),
                SuggestedDescription = "10% discount on qualifying repair services to stimulate customer bookings.",
                DiscountType = "Percentage",
                SuggestedDiscountValue = 10m,
                SuggestedMinimumSpend = 1500m,
                TargetCustomerSegment = "All Customers"
            });
        }
        else if (grouped.Count == 1)
        {
            insight = $"{grouped[0].Label} recorded ₱{grouped[0].Value:N2} in payments ({period}).";
            currentAnalysis = $"A single {period} period ({grouped[0].Label}) generated ₱{grouped[0].Value:N2} across {payments.Count:N0} payment transaction(s).";
            observations.Add($"Total collected revenue: ₱{totalRev:N2} across {payments.Count:N0} payment(s).");
            observations.Add($"Average transaction value: ₱{(payments.Count > 0 ? totalRev / payments.Count : 0m):N2}.");
            recs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateDiscount",
                ButtonText = "Create Growth Discount Promo",
                RecommendationTitle = "Build Repeat Sales Momentum",
                Rationale = "With baseline sales established in a single period, a targeted minimum-spend promotion helps grow average ticket value.",
                BiBasis = "Sales Performance (Revenue Trend)",
                BiFinding = $"{grouped[0].Label} recorded ₱{grouped[0].Value:N2} across {payments.Count:N0} payment(s).",
                ExpectedOutcome = "Increase repeat repair bookings and raise average transaction value by 10%–15%.",
                SuggestedName = "Preventive Service 10% Off",
                SuggestedPromoCode = "GROW-" + DateTime.UtcNow.ToString("MMdd"),
                SuggestedDescription = "10% off qualifying preventive maintenance & repair jobs.",
                DiscountType = "Percentage",
                SuggestedDiscountValue = 10m,
                SuggestedMinimumSpend = 2000m,
                TargetCustomerSegment = "All Customers"
            });
        }
        else
        {
            var latest = grouped[^1];
            var prev = grouped[^2];
            var peak = grouped.OrderByDescending(x => x.Value).First();
            var lowest = grouped.OrderBy(x => x.Value).First();
            double pct = prev.Value > 0 ? Math.Round((double)((latest.Value - prev.Value) / prev.Value) * 100.0, 1) : 100.0;
            string changeText = prev.Value > 0
                ? $"{(pct >= 0 ? "▲" : "▼")} {(pct >= 0 ? "+" : "")}{pct:0.#}% vs. {prev.Label}"
                : $"up from ₱0 in {prev.Label}";

            insight = $"Latest ({latest.Label}): ₱{latest.Value:N0} ({changeText}) • Peak: {peak.Label} (₱{peak.Value:N0}).";
            currentAnalysis = pct < 0
                ? $"Sales revenue declined by {Math.Abs(pct):0.#}% in {latest.Label} (₱{latest.Value:N2}) compared to {prev.Label} (₱{prev.Value:N2}). Total period revenue is ₱{totalRev:N2} across {payments.Count:N0} payments."
                : $"Sales revenue grew by {pct:0.#}% in {latest.Label} (₱{latest.Value:N2}) compared to {prev.Label} (₱{prev.Value:N2}). Total period revenue reached ₱{totalRev:N2} across {payments.Count:N0} payments.";

            observations.Add($"Total Period Revenue: ₱{totalRev:N2} ({payments.Count:N0} payments) • Average per {period} bucket: ₱{avgRev:N2}.");
            observations.Add($"Highest Period: {peak.Label} at ₱{peak.Value:N2} ({(totalRev > 0 ? Math.Round((double)(peak.Value / totalRev) * 100.0, 1) : 0):0.#}% of total).");
            observations.Add($"Lowest Period: {lowest.Label} at ₱{lowest.Value:N2} • Latest change: {changeText}.");

            if (pct < 0 || latest.Value < avgRev)
            {
                recs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = "Create Sales Recovery Promotion",
                    RecommendationTitle = "Counter Declining Sales with a Targeted Discount Campaign",
                    Rationale = $"Revenue in {latest.Label} (₱{latest.Value:N2}) dropped below {prev.Label} (₱{prev.Value:N2}) / period average (₱{avgRev:N2}). A targeted discount encourages hesitant vehicle owners to book repairs.",
                    BiBasis = "Sales Performance (Revenue Trend)",
                    BiFinding = $"Sales declined in {latest.Label} to ₱{latest.Value:N2} ({changeText}; period average ₱{avgRev:N2}).",
                    ExpectedOutcome = "Recover period-over-period revenue and lift monthly repair bookings by 15%.",
                    SuggestedName = "Service Recovery 12% Discount",
                    SuggestedPromoCode = "SAVE12-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = "Targeted 12% promotional discount triggered by recent sales dip.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = 12m,
                    SuggestedMinimumSpend = 2000m,
                    TargetCustomerSegment = "All Customers"
                });
            }
            else
            {
                recs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateLoyalty",
                    ButtonText = "Create Loyalty Rewards Program",
                    RecommendationTitle = "Lock In Strong Sales Momentum with Loyalty Points",
                    Rationale = $"Sales are trending positively in {latest.Label} (₱{latest.Value:N2}, {changeText}). Rewarding paying customers with redeemable points turns high sales volume into repeat retention.",
                    BiBasis = "Sales Performance (Revenue Trend)",
                    BiFinding = $"Strong revenue trend in {latest.Label} at ₱{latest.Value:N2} ({changeText}; total ₱{totalRev:N2}).",
                    ExpectedOutcome = "Convert recent high-paying customers into repeat loyalty members.",
                    SuggestedName = "AutoCare Spend & Earn Rewards",
                    SuggestedDescription = "Earn 1 point per ₱100 spent on completed repair jobs; 1 point = ₱1.00 discount.",
                    SuggestedPointsPerUnit = 0.01m,
                    SuggestedValuePerPoint = 1.00m,
                    SuggestedMinRedeemPoints = 100
                });
            }
        }

        recs.Add(new BiRecommendedActionDto
        {
            ActionKey = "OpenReport",
            ButtonText = "Review Sales & Payment Report",
            RecommendationTitle = "Inspect Itemized Revenue & Payment Records",
            Rationale = "Open the full Sales & Payment Report to audit individual receipts, partial payments, and branch subtotals.",
            BiBasis = "Sales Performance (Revenue Trend)",
            TargetModuleOrReport = "revenue-summary"
        });

        return new BiChartResponseDto
        {
            Title = "Sales Performance (Revenue Trend)",
            Subtitle = insight,
            PrimarySeriesName = "Sales Revenue (₱)",
            WhatItRepresents = "Measures actual collected revenue (completed and partial customer payments) grouped by your selected reporting interval to reveal cash-flow growth, seasonality, and sales dips.",
            CurrentAnalysis = currentAnalysis,
            Observations = observations,
            Recommendations = recs,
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

        var statusObs = new List<string>();
        var statusRecs = new List<BiRecommendedActionDto>();
        string statusInsight;
        string statusAnalysis;
        if (total == 0)
        {
            statusInsight = "No repair jobs recorded in the selected period.";
            statusAnalysis = "No repair orders were created within the selected date range and branch filter.";
            statusObs.Add("0 repair jobs found in the selected period.");
        }
        else
        {
            var top = points[0];
            var completedCount = counts.FirstOrDefault(x => x.Status == RepairJobStatus.Completed)?.Count ?? 0;
            var cancelledCount = counts.FirstOrDefault(x => x.Status == RepairJobStatus.Cancelled)?.Count ?? 0;
            var awaitingCount = counts.FirstOrDefault(x => x.Status == RepairJobStatus.AwaitingApproval)?.Count ?? 0;
            var onHoldCount = counts.FirstOrDefault(x => x.Status == RepairJobStatus.OnHold)?.Count ?? 0;
            var activeCount = counts.Where(x => x.Status != RepairJobStatus.Completed && x.Status != RepairJobStatus.Cancelled).Sum(x => x.Count);
            double compRate = Math.Round((double)completedCount / total * 100.0, 1);

            statusInsight = $"{top.Label} leads at {top.Percentage:0.#}% ({top.Value:N0} of {total:N0} jobs) • {completedCount:N0} completed, {activeCount:N0} active.";
            statusAnalysis = $"Out of {total:N0} total repair jobs, {completedCount:N0} ({compRate:0.#}%) are Completed and {activeCount:N0} remain active in the shop pipeline.";
            statusObs.Add($"Dominant Status: {top.Label} accounts for {top.Value:N0} job(s) ({top.Percentage:0.#}% of all jobs).");
            statusObs.Add($"Shop Completion Rate: {compRate:0.#}% ({completedCount:N0} completed, {cancelledCount:N0} cancelled).");
            if (awaitingCount > 0 || onHoldCount > 0)
                statusObs.Add($"Bottleneck Alert: {awaitingCount:N0} job(s) Awaiting Customer Approval and {onHoldCount:N0} On Hold require follow-up.");
        }

        statusRecs.Add(new BiRecommendedActionDto
        {
            ActionKey = "OpenModule",
            ButtonText = "Open Repair Jobs Board",
            RecommendationTitle = "Manage Active & Awaiting-Approval Repair Jobs",
            Rationale = "Follow up on jobs awaiting customer approval or on hold to accelerate shop turnaround.",
            BiBasis = "Repair Volume & Workload",
            TargetModuleOrReport = "RepairJobs"
        });
        statusRecs.Add(new BiRecommendedActionDto
        {
            ActionKey = "OpenReport",
            ButtonText = "View Repair Operations Report",
            RecommendationTitle = "Generate Full Repair Operations Breakdown",
            Rationale = "Inspect itemized repair orders, assigned mechanics, and billed totals.",
            BiBasis = "Repair Volume & Workload",
            TargetModuleOrReport = "repair-summary"
        });

        return new BiChartResponseDto
        {
            Title = "Repair Jobs by Status",
            Subtitle = statusInsight,
            PrimarySeriesName = "Jobs",
            WhatItRepresents = "Shows the operational pipeline distribution of all repair orders across Pending, Assigned, In Progress, On Hold, Awaiting Approval, Completed, and Cancelled states.",
            CurrentAnalysis = statusAnalysis,
            Observations = statusObs,
            Recommendations = statusRecs,
            Points = points
        };
    }

    // Graph 3 — Revenue by Branch (Bar Chart; single-branch falls back to Payment Method breakdown)
    public async Task<BiChartResponseDto> GetRevenueByBranchAsync(BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);
        var branchCount = await _db.Branches.AsNoTracking().CountAsync(ct);

        var q = _db.Payments.Include(p => p.Branch).AsNoTracking()
            .Where(p => (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) && p.PaidAt >= start && p.PaidAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(p => _ctx.AuthorizedBranchIds.Contains(p.BranchId));
        if (filter.BranchId.HasValue) q = q.Where(p => p.BranchId == filter.BranchId.Value);

        if (branchCount <= 1 || filter.BranchId.HasValue)
        {
            var byMethod = await q.GroupBy(p => p.PaymentMethod)
                .Select(g => new ChartPointDto { Label = g.Key.ToString(), Value = g.Sum(x => x.Amount) })
                .OrderByDescending(x => x.Value)
                .ToListAsync(ct);

            var totalMethodRev = byMethod.Sum(x => x.Value);
            var topShare = (byMethod.Count > 0 && totalMethodRev > 0) ? Math.Round((double)(byMethod[0].Value / totalMethodRev) * 100.0, 1) : 0;
            var methodInsight = byMethod.Count == 0
                ? "No payment transactions recorded in the selected period."
                : $"{byMethod[0].Label} is the top method at ₱{byMethod[0].Value:N0} ({topShare:0.#}% of ₱{totalMethodRev:N0}).";

            var methodObs = new List<string>();
            if (byMethod.Count > 0)
            {
                methodObs.Add($"Leading Payment Channel: {byMethod[0].Label} generated ₱{byMethod[0].Value:N2} ({topShare:0.#}% share).");
                if (byMethod.Count > 1)
                    methodObs.Add($"Lowest Payment Channel: {byMethod[^1].Label} recorded ₱{byMethod[^1].Value:N2}.");
            }

            return new BiChartResponseDto
            {
                Title = "Revenue by Payment Method",
                Subtitle = methodInsight,
                PrimarySeriesName = "Revenue (₱)",
                IsSingleBranchFallback = true,
                WhatItRepresents = "Breaks down collected repair revenue by customer payment channel (Cash, Card, Bank Transfer, E-Wallet) for single-branch view.",
                CurrentAnalysis = byMethod.Count == 0
                    ? "No payments were collected in this branch during the selected date range."
                    : $"Total revenue of ₱{totalMethodRev:N2} was collected across {byMethod.Count} payment method(s), led by {byMethod[0].Label}.",
                Observations = methodObs,
                Recommendations = new[]
                {
                    new BiRecommendedActionDto
                    {
                        ActionKey = "OpenModule",
                        ButtonText = "Open Payments Module",
                        RecommendationTitle = "Inspect Payment Receipts & Balances",
                        Rationale = "Review payment settlements, remaining balances, and sales history.",
                        BiBasis = "Sales Performance (Revenue Trend)",
                        TargetModuleOrReport = "Payments"
                    }
                },
                Points = byMethod
            };
        }

        var byBranch = await q.GroupBy(p => p.Branch.Name)
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Value)
            .ToListAsync(ct);

        var totalBranchRev = byBranch.Sum(x => x.Value);
        var branchTopShare = (byBranch.Count > 0 && totalBranchRev > 0) ? Math.Round((double)(byBranch[0].Value / totalBranchRev) * 100.0, 1) : 0;
        var branchInsight = byBranch.Count == 0
            ? "No branch revenue recorded in the selected period."
            : $"{byBranch[0].Label} leads with ₱{byBranch[0].Value:N0} ({branchTopShare:0.#}% of total across {byBranch.Count} branch(es)).";

        var branchObs = new List<string>();
        var branchRecs = new List<BiRecommendedActionDto>();
        if (byBranch.Count > 0)
        {
            branchObs.Add($"Top-Performing Branch: {byBranch[0].Label} at ₱{byBranch[0].Value:N2} ({branchTopShare:0.#}% of ₱{totalBranchRev:N2}).");
            if (byBranch.Count > 1)
            {
                var lowestBranch = byBranch[^1];
                var lowShare = totalBranchRev > 0 ? Math.Round((double)(lowestBranch.Value / totalBranchRev) * 100.0, 1) : 0;
                branchObs.Add($"Lowest-Performing Branch: {lowestBranch.Label} at ₱{lowestBranch.Value:N2} ({lowShare:0.#}% of total) — gap of ₱{(byBranch[0].Value - lowestBranch.Value):N2}.");
                branchRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = $"Create Promo for {lowestBranch.Label}",
                    RecommendationTitle = $"Boost Foot Traffic at {lowestBranch.Label}",
                    Rationale = $"{lowestBranch.Label} generated ₱{lowestBranch.Value:N2} ({lowShare:0.#}% of company revenue) compared to ₱{byBranch[0].Value:N2} at {byBranch[0].Label}. A targeted promotion can lift bookings at underperforming locations.",
                    BiBasis = "Branch Performance",
                    BiFinding = $"{lowestBranch.Label} recorded ₱{lowestBranch.Value:N2} ({lowShare:0.#}% share) vs. top branch {byBranch[0].Label} at ₱{byBranch[0].Value:N2}.",
                    ExpectedOutcome = $"Increase repair volume and revenue contribution at {lowestBranch.Label} by 15%.",
                    SuggestedName = $"{lowestBranch.Label} Service Special 10% Off",
                    SuggestedPromoCode = "BR10-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = $"Targeted 10% promotional offer to boost bookings at {lowestBranch.Label}.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = 10m,
                    SuggestedMinimumSpend = 1500m,
                    TargetCustomerSegment = "All Customers"
                });
            }
        }
        branchRecs.Add(new BiRecommendedActionDto
        {
            ActionKey = "OpenReport",
            ButtonText = "Compare Branches in Reports",
            RecommendationTitle = "Run Branch-Filtered Revenue Report",
            Rationale = "Compare itemized transactions across individual shop locations.",
            BiBasis = "Branch Performance",
            TargetModuleOrReport = "revenue-summary"
        });

        return new BiChartResponseDto
        {
            Title = "Branch Performance (Revenue by Branch)",
            Subtitle = branchInsight,
            PrimarySeriesName = "Branch Revenue (₱)",
            WhatItRepresents = "Compares collected repair revenue side-by-side across all active shop branches to highlight top-earning locations and branches needing promotional support.",
            CurrentAnalysis = byBranch.Count == 0
                ? "No branch payments were recorded in the selected date range."
                : $"Across {byBranch.Count} active branch(es), total revenue reached ₱{totalBranchRev:N2}, led by {byBranch[0].Label} (₱{byBranch[0].Value:N2}).",
            Observations = branchObs,
            Recommendations = branchRecs,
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

        var totalCatSales = points.Sum(x => x.Value);
        var topCatShare = (points.Count > 0 && totalCatSales > 0) ? Math.Round((double)(points[0].Value / totalCatSales) * 100.0, 1) : 0;
        var catInsight = points.Count == 0
            ? "No billed repair services recorded in the selected period."
            : $"{points[0].Label} is #1 at ₱{points[0].Value:N0} ({topCatShare:0.#}% of ₱{totalCatSales:N0} across {points.Count} categories).";

        var catObs = new List<string>();
        var catRecs = new List<BiRecommendedActionDto>();
        if (points.Count > 0)
        {
            var topCat = points[0];
            var avgCat = totalCatSales / points.Count;
            catObs.Add($"Top Service Category: {topCat.Label} generated ₱{topCat.Value:N2} ({topCatShare:0.#}% of ₱{totalCatSales:N2}).");
            catObs.Add($"Average Revenue per Service Category: ₱{avgCat:N2} across {points.Count} active category(ies).");

            // Scenario 5: High-Performing Service Category -> Bundle / Complementary Offer
            catRecs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateDiscount",
                ButtonText = $"Create {topCat.Label} Bundle Promo",
                RecommendationTitle = $"High-Performing Category: {topCat.Label} Bundle Offer",
                Rationale = $"{topCat.Label} is your strongest revenue driver at ₱{topCat.Value:N2} ({topCatShare:0.#}% of service sales). Bundling it with a complementary checkup or minimum-spend discount maximizes ticket value.",
                BiBasis = "Sales Performance (Revenue Trend)",
                BiFinding = $"High-performing category '{topCat.Label}' generated ₱{topCat.Value:N2} ({topCatShare:0.#}% of ₱{totalCatSales:N2} total service sales).",
                ExpectedOutcome = $"Grow complementary multi-service bookings alongside {topCat.Label} repairs.",
                SuggestedName = $"{topCat.Label} + Preventive Bundle 10% Off",
                SuggestedPromoCode = "BNDL-" + DateTime.UtcNow.ToString("MMdd"),
                SuggestedDescription = $"Complementary bundle discount for repair jobs including {topCat.Label} services.",
                DiscountType = "Percentage",
                SuggestedDiscountValue = 10m,
                SuggestedMinimumSpend = Math.Max(1500m, Math.Round(avgCat * 0.25m / 100m) * 100m),
                TargetCustomerSegment = "All Customers",
                TargetServiceCategory = topCat.Label
            });

            // Scenario 3: Low-Performing Service Category -> Category-Specific Discount
            if (points.Count > 1)
            {
                var lowCat = points[^1];
                var lowShare = totalCatSales > 0 ? Math.Round((double)(lowCat.Value / totalCatSales) * 100.0, 1) : 0;
                catObs.Add($"Underperforming Category: {lowCat.Label} recorded ₱{lowCat.Value:N2} ({lowShare:0.#}% share — below the ₱{avgCat:N2} category average).");

                catRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = $"Create {lowCat.Label} Discount Promo",
                    RecommendationTitle = $"Low-Performing Category: Boost {lowCat.Label} Bookings",
                    Rationale = $"{lowCat.Label} accounts for only {lowShare:0.#}% of service revenue (₱{lowCat.Value:N2} vs. ₱{avgCat:N2} category average). A targeted category discount encourages customers to schedule overdue {lowCat.Label} work.",
                    BiBasis = "Sales Performance (Revenue Trend)",
                    BiFinding = $"Low-performing category '{lowCat.Label}' recorded ₱{lowCat.Value:N2} ({lowShare:0.#}% share vs. ₱{avgCat:N2} average).",
                    ExpectedOutcome = $"Increase {lowCat.Label} service volume and revenue share over the next 60 days.",
                    SuggestedName = $"{lowCat.Label} Service Boost 15% Off",
                    SuggestedPromoCode = "CAT15-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = $"15% targeted discount on {lowCat.Label} repair and maintenance services.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = 15m,
                    SuggestedMinimumSpend = 1000m,
                    TargetCustomerSegment = "All Customers",
                    TargetServiceCategory = lowCat.Label
                });
            }
        }

        return new BiChartResponseDto
        {
            Title = "Sales by Service Category",
            Subtitle = catInsight,
            PrimarySeriesName = "Service Sales (₱)",
            WhatItRepresents = "Ranks itemized repair service categories (such as Engine, Brakes, Electrical, Suspension, Diagnostics) by total billed line revenue from non-cancelled repair jobs.",
            CurrentAnalysis = points.Count == 0
                ? "No itemized repair job services were billed during the selected period."
                : $"Billed service revenue totaled ₱{totalCatSales:N2} across {points.Count} category(ies), with {points[0].Label} contributing {topCatShare:0.#}%.",
            Observations = catObs,
            Recommendations = catRecs,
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

        var mechObs = new List<string>();
        string mechInsight;
        string mechAnalysis;
        if (points.Count == 0)
        {
            mechInsight = "No mechanic job assignments recorded in the selected period.";
            mechAnalysis = "No repair jobs have been assigned to mechanics within the selected date range.";
            mechObs.Add("0 mechanic assignments found for the selected filters.");
        }
        else
        {
            var topMech = points[0];
            var totalAssigned = points.Sum(x => x.Value);
            var totalDone = points.Sum(x => x.SecondaryValue);
            var rate = totalAssigned > 0 ? Math.Round((double)(totalDone / totalAssigned) * 100.0, 1) : 0;
            mechInsight = $"{topMech.Label} leads with {topMech.Value:N0} assigned ({topMech.SecondaryValue:N0} completed) • Team completion: {rate:0.#}%.";
            mechAnalysis = $"{points.Count} mechanic(s) handled {totalAssigned:N0} assigned repair jobs and completed {totalDone:N0} ({rate:0.#}% team completion rate).";
            mechObs.Add($"Highest Workload: {topMech.Label} with {topMech.Value:N0} assigned and {topMech.SecondaryValue:N0} completed.");
            if (points.Count > 1)
            {
                var lightest = points[^1];
                mechObs.Add($"Lightest Workload: {lightest.Label} with {lightest.Value:N0} assigned ({lightest.SecondaryValue:N0} completed).");
            }
            mechObs.Add($"Open Active Assignments: {(totalAssigned - totalDone):N0} job(s) still in progress across the team.");
        }

        return new BiChartResponseDto
        {
            Title = "Mechanic Performance (Assigned vs. Completed)",
            Subtitle = mechInsight,
            PrimarySeriesName = "Assigned Jobs",
            SecondarySeriesName = "Completed Jobs",
            WhatItRepresents = "Compares each mechanic's assigned repair job volume (bars) against their completed repair jobs (trend line) to monitor productivity and workload balance.",
            CurrentAnalysis = mechAnalysis,
            Observations = mechObs,
            Recommendations = new[]
            {
                new BiRecommendedActionDto
                {
                    ActionKey = "OpenModule",
                    ButtonText = "Balance Assignments in Repair Jobs",
                    RecommendationTitle = "Review & Rebalance Mechanic Assignments",
                    Rationale = "Assign pending repair jobs to mechanics with lighter active workloads to reduce turnaround time.",
                    BiBasis = "Repair Volume & Workload",
                    TargetModuleOrReport = "RepairJobs"
                }
            },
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
                    Label = monthStart.ToString("MMM yyyy"),
                    Value = newCount,
                    SecondaryValue = returningCount
                };
            }).ToList();

        var frequentCustomerCount = allJobs.GroupBy(j => j.CustomerId).Count(g => g.Count() >= 3);
        var returningCustomerCount = allJobs.GroupBy(j => j.CustomerId).Count(g => g.Count() >= 2);
        var inactive90Count = allJobs.GroupBy(j => j.CustomerId).Count(g => g.Max(x => x.CreatedAt) < DateTime.UtcNow.AddDays(-90));

        var retObs = new List<string>();
        var retRecs = new List<BiRecommendedActionDto>();
        string retentionInsight;
        string retAnalysis;

        if (points.Count == 0)
        {
            retentionInsight = "No customer visits recorded in the selected period.";
            retAnalysis = $"No active customer repair visits occurred between {start:MMMM dd, yyyy} and {end:MMMM dd, yyyy}.";
            retObs.Add($"All-time returning customers (2+ visits): {returningCustomerCount:N0} • Frequent customers (3+ visits): {frequentCustomerCount:N0}.");
            if (inactive90Count > 0)
                retObs.Add($"At-Risk Alert: {inactive90Count:N0} past customer(s) have not visited in 90+ days.");

            retRecs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateDiscount",
                ButtonText = "Create Win-Back Discount",
                RecommendationTitle = "Re-Engage Inactive Customers",
                Rationale = "Launch a win-back discount promotion to bring past customers back into the shop.",
                BiBasis = "Customer Retention Rate",
                BiFinding = $"0 visits in selected period; {inactive90Count:N0} customer(s) inactive for 90+ days.",
                ExpectedOutcome = "Reactivate dormant customers and generate repeat repair visits.",
                SuggestedName = "We Miss You 15% Win-Back Offer",
                SuggestedPromoCode = "WINBACK15",
                SuggestedDescription = "15% off service checkup & repairs for customers inactive 90+ days.",
                DiscountType = "Percentage",
                SuggestedDiscountValue = 15m,
                TargetCustomerSegment = "Inactive Customers (90+ Days)"
            });
        }
        else if (points.Count == 1)
        {
            var only = points[0];
            var tot = only.Value + only.SecondaryValue;
            var repPct = tot > 0 ? Math.Round((double)(only.SecondaryValue / tot) * 100.0, 1) : 0;
            retentionInsight = $"{only.Label}: {only.Value:N0} new vs. {only.SecondaryValue:N0} returning ({repPct:0.#}% repeat rate).";
            retAnalysis = $"In {only.Label}, {tot:N0} distinct customer(s) visited the shop: {only.Value:N0} first-time and {only.SecondaryValue:N0} returning ({repPct:0.#}% repeat rate).";
            retObs.Add($"Repeat Visit Rate: {repPct:0.#}% ({only.SecondaryValue:N0} returning vs. {only.Value:N0} new customers).");
            retObs.Add($"High-Frequency Customers (3+ lifetime visits): {frequentCustomerCount:N0} • Inactive 90+ days: {inactive90Count:N0}.");

            if (repPct < 45.0)
            {
                retRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = "Create Returning-Customer Discount",
                    RecommendationTitle = "Scenario: Boost Repeat Customer Retention",
                    Rationale = $"Returning customers represent {repPct:0.#}% of active visitors in {only.Label}. Offering a returning-customer discount incentivizes first-time visitors to come back for their next service.",
                    BiBasis = "Customer Retention Rate",
                    BiFinding = $"Repeat customer rate in {only.Label} is {repPct:0.#}% ({only.SecondaryValue:N0} returning vs. {only.Value:N0} new).",
                    ExpectedOutcome = "Increase returning customer share above 50% over the next quarter.",
                    SuggestedName = "Returning Customer 10% Care Promo",
                    SuggestedPromoCode = "RETURN10-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = "10% appreciation discount for returning repair customers.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = 10m,
                    TargetCustomerSegment = "Returning Customers (3+ Repairs)"
                });
            }
            retRecs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateLoyalty",
                ButtonText = "Create Loyalty Rewards Program",
                RecommendationTitle = "Reward Repeat & Frequent Customers with Points",
                Rationale = $"With {returningCustomerCount:N0} returning customer(s) ({frequentCustomerCount:N0} with 3+ visits), an active points program builds long-term retention.",
                BiBasis = "Customer Retention Rate",
                BiFinding = $"{only.Label} recorded {only.Value:N0} new and {only.SecondaryValue:N0} returning customers ({frequentCustomerCount:N0} frequent 3+ visit customers).",
                ExpectedOutcome = "Reward repeat service visits automatically on every completed payment.",
                SuggestedName = "AutoResync VIP Repair Rewards",
                SuggestedDescription = "Automatic points earned on every repair payment, redeemable on future visits.",
                SuggestedPointsPerUnit = 0.01m,
                SuggestedValuePerPoint = 1.00m,
                SuggestedMinRedeemPoints = 100
            });
        }
        else
        {
            var latest = points[^1];
            var prev = points[^2];
            var diffRet = latest.SecondaryValue - prev.SecondaryValue;
            var arrow = diffRet >= 0 ? "▲" : "▼";
            var tot = latest.Value + latest.SecondaryValue;
            var repPct = tot > 0 ? Math.Round((double)(latest.SecondaryValue / tot) * 100.0, 1) : 0;
            retentionInsight = $"{latest.Label}: {latest.Value:N0} new, {latest.SecondaryValue:N0} returning ({repPct:0.#}% repeat; {arrow} {(diffRet >= 0 ? "+" : "")}{diffRet:N0} vs. {prev.Label}).";

            retAnalysis = diffRet < 0
                ? $"Returning customer visits declined in {latest.Label} ({latest.SecondaryValue:N0} returning vs. {prev.SecondaryValue:N0} in {prev.Label}, {diffRet:N0}). Repeat customers made up {repPct:0.#}% of {latest.Label} visitors."
                : $"Returning customer visits held steady or grew in {latest.Label} ({latest.SecondaryValue:N0} returning vs. {prev.SecondaryValue:N0} in {prev.Label}, +{diffRet:N0}), achieving a {repPct:0.#}% repeat rate.";

            retObs.Add($"Latest Month ({latest.Label}): {latest.Value:N0} new customers and {latest.SecondaryValue:N0} returning customers ({repPct:0.#}% repeat rate).");
            retObs.Add($"Month-over-Month Returning Trend: {(diffRet >= 0 ? "+" : "")}{diffRet:N0} returning customer(s) compared to {prev.Label} ({prev.SecondaryValue:N0}).");
            retObs.Add($"Frequent Customers (3+ lifetime visits): {frequentCustomerCount:N0} • At-Risk Inactive (90+ days): {inactive90Count:N0}.");

            // Scenario 1: Declining Customer Retention
            if (diffRet < 0 || repPct < 45.0 || inactive90Count > 0)
            {
                retRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "CreateDiscount",
                    ButtonText = "Create Retention Discount Promo",
                    RecommendationTitle = diffRet < 0 ? "Declining Customer Retention Detected" : "Strengthen Returning & At-Risk Customer Retention",
                    Rationale = diffRet < 0
                        ? $"Returning customers dropped from {prev.SecondaryValue:N0} in {prev.Label} to {latest.SecondaryValue:N0} in {latest.Label}. A returning-customer or win-back discount directly incentivizes repeat visits."
                        : $"With a {repPct:0.#}% repeat rate and {inactive90Count:N0} customer(s) inactive 90+ days, a retention campaign prevents churn.",
                    BiBasis = "Customer Retention Rate",
                    BiFinding = $"{latest.Label}: {latest.SecondaryValue:N0} returning vs. {prev.SecondaryValue:N0} in {prev.Label} ({repPct:0.#}% repeat rate; {inactive90Count:N0} inactive 90+ days).",
                    ExpectedOutcome = "Reverse returning-customer drop and recover inactive vehicle owners within 45 days.",
                    SuggestedName = diffRet < 0 ? "Welcome Back 15% Retention Offer" : "Returning Customer 12% Care Promo",
                    SuggestedPromoCode = "RET-" + DateTime.UtcNow.ToString("MMdd"),
                    SuggestedDescription = "Targeted retention discount created from Customer Acquisition & Retention BI insights.",
                    DiscountType = "Percentage",
                    SuggestedDiscountValue = diffRet < 0 ? 15m : 12m,
                    TargetCustomerSegment = inactive90Count > returningCustomerCount ? "Inactive Customers (90+ Days)" : "Returning Customers (3+ Repairs)"
                });
            }

            // Scenario 4: High Customer Purchase Frequency -> Loyalty Program
            retRecs.Add(new BiRecommendedActionDto
            {
                ActionKey = "CreateLoyalty",
                ButtonText = "Create Loyalty Rewards Program",
                RecommendationTitle = frequentCustomerCount > 0
                    ? $"High Purchase Frequency: Reward {frequentCustomerCount:N0} Frequent Customer(s)"
                    : "Launch Points-Based Customer Loyalty Program",
                Rationale = frequentCustomerCount > 0
                    ? $"Your database has {frequentCustomerCount:N0} frequent customer(s) with 3+ repair visits ({returningCustomerCount:N0} returning overall). A points-based rewards program keeps your highest-value customers loyal."
                    : "A points-based loyalty program automatically rewards customers on every payment and encourages repeat maintenance visits.",
                BiBasis = "Customer Retention Rate",
                BiFinding = $"{returningCustomerCount:N0} returning customer(s) and {frequentCustomerCount:N0} high-frequency (3+ visits) customer(s) identified.",
                ExpectedOutcome = "Increase customer lifetime visits and repeat retention rate by 15%–20%.",
                SuggestedName = "Frequent Driver Loyalty Rewards",
                SuggestedDescription = "Points-based rewards program for repeat & high-frequency service customers.",
                SuggestedPointsPerUnit = 0.01m,
                SuggestedValuePerPoint = 1.00m,
                SuggestedMinRedeemPoints = 100
            });
        }

        return new BiChartResponseDto
        {
            Title = "Customer Acquisition & Retention",
            Subtitle = retentionInsight,
            PrimarySeriesName = "New Customers",
            SecondarySeriesName = "Returning Customers",
            WhatItRepresents = "Tracks distinct first-time customers versus returning repeat customers each month based on actual repair job history to measure acquisition and retention health.",
            CurrentAnalysis = retAnalysis,
            Observations = retObs,
            Recommendations = retRecs,
            Points = points
        };
    }
}
