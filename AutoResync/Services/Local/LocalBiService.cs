#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.DTOs.Tenant;
using AutoResync.domain.Enums;
using AutoResync.Services.Session;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    /// <summary>
    /// Computes Dashboard KPIs, BI Charts, and Detailed Reports directly from Local SQL Server
    /// so Analytics and Reporting work completely offline with zero cloud dependency.
    /// </summary>
    public static class LocalBiService
    {
        public static async Task<RoleDashboardResponseDto> TryGetDashboardAsync(
            DateTime start, DateTime end, int? branchId, string period, CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return null;
            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return null;

                DateTime from = start.Date;
                DateTime to = end.Date.AddDays(1).AddTicks(-1);

                var payQ = db.Payments.Include(p => p.Branch).AsNoTracking()
                    .Where(p => (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) && p.PaidAt >= from && p.PaidAt <= to);
                var jobQ = db.RepairJobs.AsNoTracking().Where(j => !j.IsDeleted && j.CreatedAt >= from && j.CreatedAt <= to);
                var custQ = db.Customers.AsNoTracking().Where(c => !c.IsDeleted && c.CreatedAt >= from && c.CreatedAt <= to);
                var assignQ = db.RepairJobAssignments
                    .Include(a => a.MechanicEmployee)
                    .Include(a => a.RepairJob)
                    .AsNoTracking()
                    .Where(a => a.IsCurrent && !a.RepairJob.IsDeleted && a.RepairJob.CreatedAt >= from && a.RepairJob.CreatedAt <= to);

                if (branchId.HasValue)
                {
                    payQ = payQ.Where(p => p.BranchId == branchId.Value);
                    jobQ = jobQ.Where(j => j.BranchId == branchId.Value);
                    custQ = custQ.Where(c => c.BranchId == branchId.Value);
                    assignQ = assignQ.Where(a => a.RepairJob.BranchId == branchId.Value);
                }

                var payments = await payQ.Select(p => new
                {
                    p.PaidAt,
                    p.Amount,
                    p.BranchId,
                    BranchName = p.Branch != null ? p.Branch.Name : ("Branch #" + p.BranchId),
                    p.PaymentMethod
                }).ToListAsync(ct);
                var jobs = await jobQ.Select(j => new { j.Id, j.Status, j.TotalCost, j.StartedAt, j.CreatedAt, j.CompletedAt }).ToListAsync(ct);
                var customers = await custQ.Select(c => new { c.CreatedAt }).ToListAsync(ct);
                var assignments = await assignQ.Select(a => new
                {
                    MechanicName = a.MechanicEmployee != null
                        ? (a.MechanicEmployee.FirstName + " " + a.MechanicEmployee.LastName).Trim()
                        : "Mechanic #" + a.MechanicEmployeeId,
                    a.RepairJob.Status
                }).ToListAsync(ct);

                int newCustomers = customers.Count;
                decimal totalRev = payments.Sum(p => p.Amount);
                int completed = jobs.Count(j => j.Status == RepairJobStatus.Completed);
                int active = jobs.Count(j => j.Status != RepairJobStatus.Completed && j.Status != RepairJobStatus.Cancelled);
                double compRate = jobs.Count > 0 ? Math.Round((double)completed / jobs.Count * 100.0, 1) : 0.0;

                var revPoints = payments
                    .GroupBy(p => p.PaidAt.ToString("yyyy-MM"))
                    .OrderBy(g => g.Key)
                    .Select(g => new ChartPointDto { Label = g.Key, Value = g.Sum(x => x.Amount) })
                    .ToList();

                var statusPoints = jobs
                    .GroupBy(j => j.Status.ToString())
                    .OrderByDescending(g => g.Count())
                    .Select(g => new ChartPointDto
                    {
                        Label = g.Key,
                        Value = g.Count(),
                        Percentage = jobs.Count > 0 ? Math.Round((double)g.Count() / jobs.Count * 100.0, 1) : 0
                    }).ToList();

                var branchRevPoints = payments
                    .GroupBy(p => p.BranchName)
                    .OrderByDescending(g => g.Sum(x => x.Amount))
                    .Select(g => new ChartPointDto
                    {
                        Label = g.Key,
                        Value = g.Sum(x => x.Amount),
                        Percentage = totalRev > 0m ? Math.Round((double)(g.Sum(x => x.Amount) / totalRev) * 100.0, 1) : 0
                    }).ToList();

                var methodPoints = payments
                    .GroupBy(p => p.PaymentMethod.ToString())
                    .OrderByDescending(g => g.Sum(x => x.Amount))
                    .Select(g => new ChartPointDto
                    {
                        Label = g.Key,
                        Value = g.Sum(x => x.Amount),
                        Percentage = totalRev > 0m ? Math.Round((double)(g.Sum(x => x.Amount) / totalRev) * 100.0, 1) : 0
                    }).ToList();

                var mechPoints = assignments
                    .GroupBy(a => a.MechanicName)
                    .OrderByDescending(g => g.Count())
                    .Take(8)
                    .Select(g => new ChartPointDto
                    {
                        Label = g.Key,
                        Value = g.Count(),
                        SecondaryValue = g.Count(x => x.Status == RepairJobStatus.Completed)
                    }).ToList();

                var custTrendPoints = customers
                    .GroupBy(c => c.CreatedAt.ToString("yyyy-MM"))
                    .OrderBy(g => g.Key)
                    .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
                    .ToList();

                bool canManagePromotions = !UserSession.IsStarterPlan
                    && UserSession.Roles != null
                    && UserSession.Roles.Any(r =>
                        string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase));

                // --- 1. Sales Performance (Revenue Trend) insights ---
                decimal revAvg = revPoints.Count > 0 ? revPoints.Average(p => p.Value) : 0m;
                ChartPointDto revMax = revPoints.OrderByDescending(p => p.Value).FirstOrDefault();
                ChartPointDto revMin = revPoints.OrderBy(p => p.Value).FirstOrDefault();
                ChartPointDto revLatest = revPoints.Count > 0 ? revPoints[revPoints.Count - 1] : null;
                ChartPointDto revPrev = revPoints.Count > 1 ? revPoints[revPoints.Count - 2] : null;
                double revChangePct = (revLatest != null && revPrev != null && revPrev.Value > 0m)
                    ? Math.Round((double)((revLatest.Value - revPrev.Value) / revPrev.Value) * 100.0, 1)
                    : 0.0;
                bool revDeclined = revLatest != null && revPrev != null && revLatest.Value < revPrev.Value;
                string revAnalysis = revLatest != null && revPrev != null
                    ? string.Format("Sales revenue {0} by {1:0.#}% in {2} (\u20B1{3:N2}) compared to {4} (\u20B1{5:N2}). Total period revenue is \u20B1{6:N2} across {7} payment(s).",
                        revDeclined ? "declined" : "grew", Math.Abs(revChangePct), revLatest.Label, revLatest.Value, revPrev.Label, revPrev.Value, totalRev, payments.Count)
                    : string.Format("Total collected revenue is \u20B1{0:N2} across {1} payment(s) in the selected period.", totalRev, payments.Count);
                var revObs = new List<string>
                {
                    string.Format("Total Period Revenue: \u20B1{0:N2} ({1} payments) \u2022 Average per bucket: \u20B1{2:N2}.", totalRev, payments.Count, revAvg)
                };
                if (revMax != null)
                {
                    double maxShare = totalRev > 0m ? Math.Round((double)(revMax.Value / totalRev) * 100.0, 1) : 0.0;
                    revObs.Add(string.Format("Highest Period: {0} at \u20B1{1:N2} ({2:0.#}% of total).", revMax.Label, revMax.Value, maxShare));
                }
                if (revMin != null)
                {
                    string changeSuffix = (revLatest != null && revPrev != null)
                        ? string.Format(" \u2022 Latest change: {0}{1:0.#}% vs. {2}.", revChangePct >= 0 ? "+" : "", revChangePct, revPrev.Label)
                        : string.Empty;
                    revObs.Add(string.Format("Lowest Period: {0} at \u20B1{1:N2}{2}", revMin.Label, revMin.Value, changeSuffix));
                }
                var revRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    revRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = revDeclined ? "Create Sales Recovery Promotion" : "Create Growth Promotion",
                        RecommendationTitle = revDeclined
                            ? "Counter Declining Sales with a Targeted Discount Campaign"
                            : "Sustain Revenue Momentum with a Targeted Promotion",
                        Rationale = revLatest != null && revPrev != null
                            ? string.Format("Revenue in {0} (\u20B1{1:N2}) vs. {2} (\u20B1{3:N2}) / period average (\u20B1{4:N2}). A targeted discount encourages hesitant vehicle owners to book repairs.",
                                revLatest.Label, revLatest.Value, revPrev.Label, revPrev.Value, revAvg)
                            : "Launch a targeted discount campaign to encourage vehicle owners to book preventive maintenance and repairs.",
                        BiBasis = "Sales Performance (Revenue Trend)",
                        BiFinding = revAnalysis,
                        ExpectedOutcome = "Recover bookings and lift monthly collected revenue by converting deferred repair leads.",
                        SuggestedName = revDeclined ? "Sales Recovery 10% Off" : "Seasonal Service Special",
                        SuggestedPromoCode = revDeclined ? "RECOVER10" : "SERVICE10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                revRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Sales & Payment Report",
                    RecommendationTitle = "Inspect Itemized Revenue & Payment Records",
                    Rationale = "Open the full Sales & Payment Report to audit individual receipts, partial payments, and branch subtotals.",
                    TargetModuleOrReport = "revenue-summary"
                });

                // --- 2. Repair Jobs by Status insights ---
                ChartPointDto topStatus = statusPoints.FirstOrDefault();
                string statusAnalysis = jobs.Count > 0
                    ? string.Format("{0} of {1} repair job(s) are completed ({2:0.#}% completion rate), with {3} job(s) still active.", completed, jobs.Count, compRate, active)
                    : "No repair jobs were recorded during the selected date range.";
                var statusObs = new List<string>
                {
                    string.Format("Total Jobs: {0} \u2022 Completed: {1} ({2:0.#}%) \u2022 Active: {3}.", jobs.Count, completed, compRate, active)
                };
                if (topStatus != null)
                    statusObs.Add(string.Format("Largest Status Group: {0} with {1} job(s) ({2:0.#}% of total).", topStatus.Label, topStatus.Value, topStatus.Percentage));
                var statusRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    statusRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Quick-Turnaround Promo",
                        RecommendationTitle = "Fill Service Bays with a Preventive Maintenance Promo",
                        Rationale = string.Format("With {0} active and {1} completed job(s), a scheduled PMS offer helps smooth bay utilization.", active, completed),
                        BiBasis = "Repair Jobs by Status",
                        BiFinding = statusAnalysis,
                        ExpectedOutcome = "Maintain steady bay throughput and improve completed job volume.",
                        SuggestedName = "PMS Bay Booster 10%",
                        SuggestedPromoCode = "PMSBOOST10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                statusRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Repair Summary Report",
                    RecommendationTitle = "Inspect Repair Job Pipeline & Status Breakdown",
                    Rationale = "Review all active, on-hold, and completed repair jobs in the Repair Job Summary Report.",
                    TargetModuleOrReport = "repair-summary"
                });

                // --- 3. Revenue by Branch insights ---
                ChartPointDto topBranch = branchRevPoints.FirstOrDefault();
                ChartPointDto lowBranch = branchRevPoints.Count > 1 ? branchRevPoints[branchRevPoints.Count - 1] : null;
                string branchAnalysis = topBranch != null
                    ? (lowBranch != null
                        ? string.Format("{0} leads revenue with \u20B1{1:N2} ({2:0.#}%), while {3} contributed \u20B1{4:N2} ({5:0.#}%).",
                            topBranch.Label, topBranch.Value, topBranch.Percentage, lowBranch.Label, lowBranch.Value, lowBranch.Percentage)
                        : string.Format("{0} generated \u20B1{1:N2} (100% of collected revenue) across the selected period.", topBranch.Label, topBranch.Value))
                    : "No branch revenue data is available for the selected period.";
                var branchObs = new List<string>
                {
                    string.Format("Active Revenue-Generating Branches: {0} \u2022 Combined Revenue: \u20B1{1:N2}.", branchRevPoints.Count, totalRev)
                };
                if (topBranch != null)
                    branchObs.Add(string.Format("Top Branch: {0} at \u20B1{1:N2} ({2:0.#}% share).", topBranch.Label, topBranch.Value, topBranch.Percentage));
                if (lowBranch != null)
                    branchObs.Add(string.Format("Lowest Branch: {0} at \u20B1{1:N2} ({2:0.#}% share).", lowBranch.Label, lowBranch.Value, lowBranch.Percentage));
                var branchRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    branchRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Branch Boost Promotion",
                        RecommendationTitle = "Lift Lower-Performing Branch Bookings",
                        Rationale = lowBranch != null
                            ? string.Format("Run a localized 10% discount campaign targeting {0} to close the gap with {1}.", lowBranch.Label, topBranch.Label)
                            : "Create a branch-wide promotional discount to attract new walk-in customers.",
                        BiBasis = "Revenue by Branch",
                        BiFinding = branchAnalysis,
                        ExpectedOutcome = "Increase customer bookings and balance revenue across branches.",
                        SuggestedName = "Branch Boost 10% Off",
                        SuggestedPromoCode = "BRANCH10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                branchRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Overall Branch Report",
                    RecommendationTitle = "Compare Cross-Module Branch Performance",
                    Rationale = "Audit branch-level revenue, repair jobs, inquiries, and equipment in the Overall Branch Report.",
                    TargetModuleOrReport = "overall-branch"
                });

                // --- 4. Revenue by Payment Method insights ---
                ChartPointDto topMethod = methodPoints.FirstOrDefault();
                string methodAnalysis = topMethod != null
                    ? string.Format("{0} is the most used payment method, accounting for \u20B1{1:N2} ({2:0.#}% of total revenue).", topMethod.Label, topMethod.Value, topMethod.Percentage)
                    : "No payment method transactions recorded in this period.";
                var methodObs = new List<string>
                {
                    string.Format("Payment Methods Recorded: {0} \u2022 Total Payments: {1}.", methodPoints.Count, payments.Count)
                };
                if (topMethod != null)
                    methodObs.Add(string.Format("Leading Method: {0} (\u20B1{1:N2}, {2:0.#}% share).", topMethod.Label, topMethod.Value, topMethod.Percentage));
                var methodRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    methodRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Payment-Incentive Promo",
                        RecommendationTitle = "Reward Prompt Full Payments with a Discount",
                        Rationale = "Incentivize customers paying in full on completion to reduce outstanding repair balances and accelerate cash flow.",
                        BiBasis = "Revenue by Payment Method",
                        BiFinding = methodAnalysis,
                        ExpectedOutcome = "Faster settlement of repair invoices and lower receivables.",
                        SuggestedName = "Prompt Payment 10% Off",
                        SuggestedPromoCode = "PAYNOW10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                methodRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Sales & Payment Report",
                    RecommendationTitle = "Audit Individual Payment Receipts",
                    Rationale = "Review itemized payment methods, references, and partial vs. completed statuses.",
                    TargetModuleOrReport = "revenue-summary"
                });

                // --- 5. Mechanic Workload insights ---
                ChartPointDto busiestMech = mechPoints.FirstOrDefault();
                int totalMechCompleted = assignments.Count(a => a.Status == RepairJobStatus.Completed);
                string mechAnalysis = busiestMech != null
                    ? string.Format("{0} currently handles the highest workload with {1:N0} assigned job(s) ({2:N0} completed).", busiestMech.Label, busiestMech.Value, busiestMech.SecondaryValue)
                    : "No mechanic assignments were recorded during the selected period.";
                var mechObs = new List<string>
                {
                    string.Format("Total Assigned Jobs: {0} \u2022 Completed Assignments: {1}.", assignments.Count, totalMechCompleted)
                };
                if (busiestMech != null)
                    mechObs.Add(string.Format("Highest Workload: {0} ({1:N0} assigned, {2:N0} completed).", busiestMech.Label, busiestMech.Value, busiestMech.SecondaryValue));
                var mechRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    mechRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Off-Peak Service Promo",
                        RecommendationTitle = "Shift Demand to Available Mechanics",
                        Rationale = "Use off-peak service discounts to distribute repair volume evenly across available mechanics.",
                        BiBasis = "Mechanic Workload (Assigned Jobs)",
                        BiFinding = mechAnalysis,
                        ExpectedOutcome = "Improved turnaround times and balanced shop workload.",
                        SuggestedName = "Midweek Service 10% Off",
                        SuggestedPromoCode = "MIDWEEK10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                mechRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Repair Summary Report",
                    RecommendationTitle = "Inspect Mechanic Assignment History",
                    Rationale = "Open the Repair Job Summary Report to review job completion and service details.",
                    TargetModuleOrReport = "repair-summary"
                });

                // --- 6. Customer Acquisition Trend insights ---
                ChartPointDto peakCust = custTrendPoints.OrderByDescending(p => p.Value).FirstOrDefault();
                string custAnalysis = string.Format("{0} new customer(s) registered during the selected period{1}.",
                    newCustomers,
                    peakCust != null ? string.Format(", peaking in {0} with {1:N0} registration(s)", peakCust.Label, peakCust.Value) : string.Empty);
                var custObs = new List<string>
                {
                    string.Format("Total New Customers: {0} across {1} monthly bucket(s).", newCustomers, custTrendPoints.Count)
                };
                if (peakCust != null)
                    custObs.Add(string.Format("Peak Registration Period: {0} ({1:N0} new customers).", peakCust.Label, peakCust.Value));
                var custRecs = new List<BiRecommendedActionDto>();
                if (canManagePromotions)
                {
                    custRecs.Add(new BiRecommendedActionDto
                    {
                        ActionKey = "CreateDiscount",
                        ButtonText = "Create Repeat-Visit Promotion",
                        RecommendationTitle = "Convert New Customers into Repeat Clients",
                        Rationale = string.Format("Offer a welcome-back discount to the {0} recently acquired customer(s) to drive second visits and loyalty.", newCustomers),
                        BiBasis = "Customer Acquisition Trend",
                        BiFinding = custAnalysis,
                        ExpectedOutcome = "Higher returning-customer rate and stronger lifetime value.",
                        SuggestedName = "Welcome Back 10% Off",
                        SuggestedPromoCode = "COMEBACK10",
                        DiscountType = "Percentage",
                        SuggestedDiscountValue = 10m
                    });
                }
                custRecs.Add(new BiRecommendedActionDto
                {
                    ActionKey = "OpenReport",
                    ButtonText = "Review Overall Branch Report",
                    RecommendationTitle = "Track Customer Growth by Branch",
                    Rationale = "Inspect customer counts, inquiries, and resulting repair jobs per branch.",
                    TargetModuleOrReport = "overall-branch"
                });

                var allCharts = new List<DashboardChartItemDto>
                {
                    new DashboardChartItemDto
                    {
                        ChartType = "Area",
                        Data = new BiChartResponseDto
                        {
                            Title = "Sales Performance (Revenue Trend)",
                            Subtitle = "Total collected revenue: \u20B1" + totalRev.ToString("N2"),
                            PrimarySeriesName = "Revenue (\u20B1)",
                            WhatItRepresents = "Measures actual collected revenue (completed and partial customer payments) grouped by your selected reporting interval to reveal cash-flow growth, seasonality, and sales dips.",
                            CurrentAnalysis = revAnalysis,
                            Observations = revObs,
                            Recommendations = revRecs,
                            Points = revPoints
                        }
                    },
                    new DashboardChartItemDto
                    {
                        ChartType = "Doughnut",
                        Data = new BiChartResponseDto
                        {
                            Title = "Repair Jobs by Status",
                            Subtitle = completed + " completed, " + active + " active of " + jobs.Count + " total",
                            PrimarySeriesName = "Jobs",
                            WhatItRepresents = "Shows the distribution of repair jobs across workflow statuses (Pending, Assigned, InProgress, Completed, etc.) to highlight operational bottlenecks.",
                            CurrentAnalysis = statusAnalysis,
                            Observations = statusObs,
                            Recommendations = statusRecs,
                            Points = statusPoints
                        }
                    },
                    new DashboardChartItemDto
                    {
                        ChartType = "Column",
                        Data = new BiChartResponseDto
                        {
                            Title = "Revenue by Branch",
                            Subtitle = branchRevPoints.Count + " active branch(es) contributing to revenue",
                            PrimarySeriesName = "Revenue (\u20B1)",
                            WhatItRepresents = "Compares total collected revenue across your active branches so you can spot top performers and locations needing promotional support.",
                            CurrentAnalysis = branchAnalysis,
                            Observations = branchObs,
                            Recommendations = branchRecs,
                            Points = branchRevPoints
                        }
                    },
                    new DashboardChartItemDto
                    {
                        ChartType = "Column",
                        Data = new BiChartResponseDto
                        {
                            Title = "Revenue by Payment Method",
                            Subtitle = payments.Count + " completed/partial payment(s) by method",
                            PrimarySeriesName = "Revenue (\u20B1)",
                            WhatItRepresents = "Breaks down collected payments by payment method (Cash, Card, GCash, Bank Transfer, etc.) to understand customer payment preferences.",
                            CurrentAnalysis = methodAnalysis,
                            Observations = methodObs,
                            Recommendations = methodRecs,
                            Points = methodPoints
                        }
                    },
                    new DashboardChartItemDto
                    {
                        ChartType = "Bar",
                        Data = new BiChartResponseDto
                        {
                            Title = "Mechanic Workload (Assigned Jobs)",
                            Subtitle = assignments.Count + " assigned job(s) across active mechanics",
                            PrimarySeriesName = "Assigned Jobs",
                            SecondarySeriesName = "Completed",
                            WhatItRepresents = "Tracks how many repair jobs are currently assigned to and completed by each mechanic to support balanced workload planning.",
                            CurrentAnalysis = mechAnalysis,
                            Observations = mechObs,
                            Recommendations = mechRecs,
                            Points = mechPoints
                        }
                    },
                    new DashboardChartItemDto
                    {
                        ChartType = "Line",
                        Data = new BiChartResponseDto
                        {
                            Title = "Customer Acquisition Trend",
                            Subtitle = newCustomers + " new customer(s) registered in period",
                            PrimarySeriesName = "New Customers",
                            WhatItRepresents = "Tracks new customer registrations over time to evaluate lead conversion and marketing effectiveness.",
                            CurrentAnalysis = custAnalysis,
                            Observations = custObs,
                            Recommendations = custRecs,
                            Points = custTrendPoints
                        }
                    }
                };

                int maxCharts = UserSession.IsStarterPlan ? 2 : (UserSession.IsProfessionalPlan ? 4 : 6);

                return new RoleDashboardResponseDto
                {
                    Title = "Executive Dashboard (Local SQL)",
                    Subtitle = string.Format("Loaded directly from local SQL Server ({0:MMM d} \u2013 {1:MMM d, yyyy}).", from, to),
                    CanFilterByBranch = !UserSession.IsStarterPlan,
                    Kpis = new List<DashboardKpiCardDto>
                    {
                        new DashboardKpiCardDto { Title = "Total Revenue", Value = "\u20B1" + totalRev.ToString("N2"), Subtitle = payments.Count + " payment(s) in period", Accent = "Primary" },
                        new DashboardKpiCardDto { Title = "Total Repair Jobs", Value = jobs.Count.ToString("N0"), Subtitle = active + " active, " + completed + " completed", Accent = "Primary" },
                        new DashboardKpiCardDto { Title = "Completed Jobs", Value = completed.ToString("N0"), Subtitle = compRate.ToString("0.#") + "% completion rate", Accent = "Success" },
                        new DashboardKpiCardDto { Title = "New Customers", Value = newCustomers.ToString("N0"), Subtitle = "Registered in local DB", Accent = "Success" }
                    },
                    Charts = allCharts.Take(maxCharts).ToList()
                };
            }
            catch
            {
                return null;
            }
        }

        public static async Task<DetailedReportResponseDto> TryGetDetailedReportAsync(
            string reportType, DateTime start, DateTime end, int? branchId, CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return null;
            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return null;

                DateTime from = start.Date;
                DateTime to = end.Date.AddDays(1).AddTicks(-1);
                string type = (reportType ?? "revenue-summary").ToLowerInvariant();

                if (type == "overall-branch")
                {
                    var branchQ = db.Branches.AsNoTracking().Where(b => !b.IsDeleted);
                    if (branchId.HasValue) branchQ = branchQ.Where(b => b.Id == branchId.Value);
                    var branches = await branchQ.OrderBy(b => b.Name).ToListAsync(ct);
                    var branchIds = branches.Select(b => b.Id).ToList();

                    var jobs = await db.RepairJobs
                        .Include(j => j.Branch).Include(j => j.Customer).Include(j => j.Vehicle)
                        .AsNoTracking()
                        .Where(j => !j.IsDeleted && branchIds.Contains(j.BranchId) && j.CreatedAt >= from && j.CreatedAt <= to)
                        .OrderByDescending(j => j.CreatedAt)
                        .ToListAsync(ct);

                    var payments = await db.Payments
                        .Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob)
                        .AsNoTracking()
                        .Where(p => branchIds.Contains(p.BranchId) && p.PaidAt >= from && p.PaidAt <= to)
                        .OrderByDescending(p => p.PaidAt)
                        .ToListAsync(ct);

                    var customers = await db.Customers.AsNoTracking()
                        .Where(c => !c.IsDeleted && branchIds.Contains(c.BranchId))
                        .Select(c => new { c.BranchId })
                        .ToListAsync(ct);

                    var inquiries = await db.CustomerInquiries
                        .Include(i => i.Branch)
                        .AsNoTracking()
                        .Where(i => !i.IsDeleted && branchIds.Contains(i.BranchId) && i.CreatedAt >= from && i.CreatedAt <= to)
                        .OrderByDescending(i => i.CreatedAt)
                        .ToListAsync(ct);

                    var equipment = await db.Equipment
                        .Include(e => e.Branch)
                        .AsNoTracking()
                        .Where(e => !e.IsDeleted && branchIds.Contains(e.BranchId))
                        .OrderBy(e => e.Name)
                        .ToListAsync(ct);

                    var feedback = await db.CustomerFeedback
                        .Include(f => f.Branch).Include(f => f.Customer)
                        .AsNoTracking()
                        .Where(f => !f.IsDeleted && branchIds.Contains(f.BranchId) && f.CreatedAt >= from && f.CreatedAt <= to)
                        .OrderByDescending(f => f.CreatedAt)
                        .ToListAsync(ct);

                    var overallRows = new List<DetailedReportRowDto>();
                    decimal grandRev = 0m;
                    decimal grandOut = 0m;

                    // 1. Per-branch executive overview rows
                    foreach (var b in branches)
                    {
                        var bJobs = jobs.Where(j => j.BranchId == b.Id).ToList();
                        int compJobs = bJobs.Count(j => j.Status == RepairJobStatus.Completed);
                        decimal bRev = payments.Where(p => p.BranchId == b.Id && (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial)).Sum(p => p.Amount);
                        decimal bJobVal = bJobs.Where(j => j.Status != RepairJobStatus.Cancelled).Sum(j => j.TotalCost);
                        decimal bOut = Math.Max(0m, bJobVal - bRev);
                        int bCust = customers.Count(c => c.BranchId == b.Id);
                        int bInq = inquiries.Count(i => i.BranchId == b.Id);
                        int bEqAvail = equipment.Where(e => e.BranchId == b.Id).Sum(e => e.AvailableQuantity);
                        int bEqTot = equipment.Where(e => e.BranchId == b.Id).Sum(e => e.TotalQuantity);
                        int bComp = feedback.Count(f => f.BranchId == b.Id && f.IsComplaint);

                        grandRev += bRev;
                        grandOut += bOut;

                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = b.Name,
                            Col2 = "Branch Overview",
                            Col3 = b.Code ?? ("BR-" + b.Id),
                            Col4 = string.Format("{0:MMM dd} - {1:MMM dd, yyyy}", from, to),
                            Col5 = string.Format("Jobs: {0}/{1} completed | Customers: {2} | Inquiries: {3} | Equipment: {4}/{5} avail | Complaints: {6} | Outstanding: \u20B1{7:N2}",
                                compJobs, bJobs.Count, bCust, bInq, bEqAvail, bEqTot, bComp, bOut),
                            NumericValue = bRev
                        });
                    }

                    // 2. Detailed Payments
                    foreach (var p in payments)
                    {
                        string custName = p.Customer != null ? (p.Customer.FirstName + " " + p.Customer.LastName).Trim() : "-";
                        string jobNo = p.RepairJob != null ? p.RepairJob.JobNumber : "-";
                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = p.Branch != null ? p.Branch.Name : "-",
                            Col2 = "Payment",
                            Col3 = p.ReferenceNumber,
                            Col4 = p.PaidAt.ToString("MMM dd, yyyy"),
                            Col5 = string.Format("Customer: {0} | Job: {1} | Method: {2} | Status: {3}", custName, jobNo, p.PaymentMethod, p.Status),
                            NumericValue = (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) ? p.Amount : 0m
                        });
                    }

                    // 3. Detailed Repair Jobs
                    foreach (var j in jobs)
                    {
                        string custName = j.Customer != null ? (j.Customer.FirstName + " " + j.Customer.LastName).Trim() : "-";
                        string plate = j.Vehicle != null ? (j.Vehicle.PlateNumber + " " + j.Vehicle.Make + " " + j.Vehicle.Model).Trim() : "-";
                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = j.Branch != null ? j.Branch.Name : "-",
                            Col2 = "Repair Job",
                            Col3 = j.JobNumber,
                            Col4 = j.CreatedAt.ToString("MMM dd, yyyy"),
                            Col5 = string.Format("Customer: {0} | Vehicle: {1} | Issue: {2} | Status: {3}", custName, plate, j.ReportedIssue, j.Status),
                            NumericValue = j.TotalCost
                        });
                    }

                    // 4. Detailed Inquiries
                    foreach (var inq in inquiries)
                    {
                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = inq.Branch != null ? inq.Branch.Name : "-",
                            Col2 = "Inquiry",
                            Col3 = inq.ReferenceNumber,
                            Col4 = inq.CreatedAt.ToString("MMM dd, yyyy"),
                            Col5 = string.Format("Contact: {0} ({1}) | Subject: {2} | Status: {3} | {4}",
                                inq.ContactName, inq.ContactNumber, inq.Subject, inq.Status, inq.CustomerId.HasValue ? "Converted" : "Lead"),
                            NumericValue = 0m
                        });
                    }

                    // 5. Detailed Equipment
                    foreach (var eq in equipment)
                    {
                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = eq.Branch != null ? eq.Branch.Name : "-",
                            Col2 = "Equipment",
                            Col3 = eq.EquipmentCode,
                            Col4 = eq.CreatedAt.ToString("MMM dd, yyyy"),
                            Col5 = string.Format("{0} ({1}) | Condition: {2} | Status: {3} | Units: {4}/{5} available",
                                eq.Name, eq.Category, eq.Condition, eq.Status, eq.AvailableQuantity, eq.TotalQuantity),
                            NumericValue = 0m
                        });
                    }

                    // 6. Detailed Feedback & Complaints
                    foreach (var f in feedback)
                    {
                        string custName = f.Customer != null ? (f.Customer.FirstName + " " + f.Customer.LastName).Trim() : "-";
                        overallRows.Add(new DetailedReportRowDto
                        {
                            Col1 = f.Branch != null ? f.Branch.Name : "-",
                            Col2 = f.IsComplaint ? "Complaint" : "Feedback",
                            Col3 = f.ReferenceNumber,
                            Col4 = f.CreatedAt.ToString("MMM dd, yyyy"),
                            Col5 = string.Format("Customer: {0} | Subject: {1} | Category: {2} | Status: {3}{4}",
                                custName, f.Subject, f.Category, f.Status, f.Rating.HasValue ? (" | Rating: " + f.Rating.Value + "/5") : string.Empty),
                            NumericValue = 0m
                        });
                    }

                    return new DetailedReportResponseDto
                    {
                        ReportTitle = "Overall Branch Report (All Modules)",
                        Description = "Complete cross-module operational and financial report per branch.",
                        StartDate = from,
                        EndDate = to,
                        Headers = new List<string> { "Branch", "Module", "Reference", "Date", "Full Details", "Amount (\u20B1)" },
                        Rows = overallRows,
                        TotalAmount = grandRev,
                        SummaryText = string.Format("{0} branch(es) | {1} total record(s) | {2} jobs, {3} payments, {4} inquiries, {5} equipment, {6} feedback/complaints | Net Revenue: \u20B1{7:N2} | Outstanding: \u20B1{8:N2}",
                            branches.Count, overallRows.Count, jobs.Count, payments.Count, inquiries.Count, equipment.Count, feedback.Count, grandRev, grandOut)
                    };
                }

                if (type == "outstanding-payments")
                {
                    var q = db.RepairJobs.Include(j => j.Customer).Include(j => j.Vehicle).Include(j => j.Payments).AsNoTracking()
                        .Where(j => !j.IsDeleted && j.Status != RepairJobStatus.Cancelled && j.CreatedAt >= from && j.CreatedAt <= to);
                    if (branchId.HasValue) q = q.Where(j => j.BranchId == branchId.Value);
                    var jobs = await q.ToListAsync(ct);
                    var rows = new List<DetailedReportRowDto>();
                    foreach (var j in jobs)
                    {
                        decimal paid = j.Payments.Where(p => p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial).Sum(p => p.Amount);
                        decimal balance = j.TotalCost - paid;
                        if (balance > 0)
                        {
                            rows.Add(new DetailedReportRowDto
                            {
                                Col1 = j.JobNumber,
                                Col2 = (j.Customer.FirstName + " " + j.Customer.LastName).Trim(),
                                Col3 = j.Vehicle.PlateNumber,
                                Col4 = j.Status.ToString(),
                                Col5 = string.Format("Total \u20B1{0:N2} / Paid \u20B1{1:N2}", j.TotalCost, paid),
                                NumericValue = balance
                            });
                        }
                    }
                    decimal total = rows.Sum(r => r.NumericValue);
                    return new DetailedReportResponseDto
                    {
                        ReportTitle = "Outstanding Payments Report (Local SQL)",
                        Description = "Repair jobs with remaining unpaid balances.",
                        StartDate = from, EndDate = to,
                        Headers = new List<string> { "Job No.", "Customer", "Plate", "Status", "Total vs Paid", "Balance Due (\u20B1)" },
                        Rows = rows, TotalAmount = total,
                        SummaryText = rows.Count + " unpaid job(s) | Total Outstanding: \u20B1" + total.ToString("N2")
                    };
                }

                if (type == "equipment-availability")
                {
                    var q = db.Equipment.Include(e => e.Branch).AsNoTracking().Where(e => !e.IsDeleted);
                    if (branchId.HasValue) q = q.Where(e => e.BranchId == branchId.Value);
                    var rows = await q.OrderBy(e => e.Name).Select(e => new DetailedReportRowDto
                    {
                        Col1 = e.EquipmentCode, Col2 = e.Name, Col3 = e.Category,
                        Col4 = e.Condition + " (" + e.Status + ")", Col5 = e.Branch.Name,
                        NumericValue = e.AvailableQuantity
                    }).ToListAsync(ct);
                    decimal total = rows.Sum(r => r.NumericValue);
                    return new DetailedReportResponseDto
                    {
                        ReportTitle = "Equipment Availability Report (Local SQL)",
                        Description = "Current condition, status, and available units of shop tools.",
                        StartDate = from, EndDate = to,
                        Headers = new List<string> { "Code", "Equipment", "Category", "Condition & Status", "Branch", "Available Qty" },
                        Rows = rows, TotalAmount = total,
                        SummaryText = rows.Count + " equipment item(s) | Total Available Units: " + total.ToString("N0")
                    };
                }

                if (type == "repair-summary")
                {
                    var q = db.RepairJobs.Include(j => j.Customer).Include(j => j.Vehicle).Include(j => j.Branch).AsNoTracking()
                        .Where(j => !j.IsDeleted && j.CreatedAt >= from && j.CreatedAt <= to);
                    if (branchId.HasValue) q = q.Where(j => j.BranchId == branchId.Value);
                    var rows = await q.OrderByDescending(j => j.CreatedAt).Select(j => new DetailedReportRowDto
                    {
                        Col1 = j.JobNumber, Col2 = j.CreatedAt.ToString("yyyy-MM-dd"),
                        Col3 = (j.Customer.FirstName + " " + j.Customer.LastName).Trim(),
                        Col4 = j.Vehicle.PlateNumber + " — " + j.Status, Col5 = j.Branch.Name,
                        NumericValue = j.TotalCost
                    }).ToListAsync(ct);
                    decimal total = rows.Sum(r => r.NumericValue);
                    return new DetailedReportResponseDto
                    {
                        ReportTitle = "Repair Job Summary Report (Local SQL)",
                        Description = "Generated directly from Local SQL Server.",
                        StartDate = from, EndDate = to,
                        Headers = new List<string> { "Job No.", "Created", "Customer", "Vehicle & Status", "Branch", "Job Total (\u20B1)" },
                        Rows = rows, TotalAmount = total,
                        SummaryText = rows.Count + " repair job(s) | Combined Value: \u20B1" + total.ToString("N2")
                    };
                }

                var pq = db.Payments.Include(p => p.Customer).Include(p => p.Branch).AsNoTracking()
                    .Where(p => p.PaidAt >= from && p.PaidAt <= to);
                if (branchId.HasValue) pq = pq.Where(p => p.BranchId == branchId.Value);
                var payRows = await pq.OrderByDescending(p => p.PaidAt).Select(p => new DetailedReportRowDto
                {
                    Col1 = p.ReferenceNumber, Col2 = p.PaidAt.ToString("MMMM dd, yyyy"),
                    Col3 = (p.Customer.FirstName + " " + p.Customer.LastName).Trim(),
                    Col4 = p.PaymentMethod + " (" + p.Status + ")", Col5 = p.Branch.Name,
                    NumericValue = (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) ? p.Amount : 0m
                }).ToListAsync(ct);
                decimal payTotal = payRows.Sum(r => r.NumericValue);
                return new DetailedReportResponseDto
                {
                    ReportTitle = "Revenue & Payment History Report (Local SQL)",
                    Description = "Generated directly from Local SQL Server.",
                    StartDate = from, EndDate = to,
                    Headers = new List<string> { "Reference", "Date", "Customer", "Method & Status", "Branch", "Valid Amount (\u20B1)" },
                    Rows = payRows, TotalAmount = payTotal,
                    SummaryText = payRows.Count + " transaction(s) | Net Completed Revenue: \u20B1" + payTotal.ToString("N2")
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
#endif
