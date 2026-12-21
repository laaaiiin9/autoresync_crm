#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public sealed class LocalRepairJobStore
    {
        private string ConnectionString => AppSettings.LocalDatabaseConnection;

        public async Task<PagedResultDto<RepairJobDto>> TryGetPagedAsync(
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived,
            int? branchId,
            string statusFilter = null,
            int? mechanicEmployeeId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return null;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return null;

                var query = db.RepairJobs
                    .IgnoreQueryFilters()
                    .Include(x => x.Branch)
                    .Include(x => x.Customer)
                    .Include(x => x.Vehicle)
                    .Include(x => x.Assignments.Where(a => a.IsCurrent))
                        .ThenInclude(a => a.MechanicEmployee)
                    .AsNoTracking()
                    .AsQueryable();

                if (!includeArchived) query = query.Where(x => !x.IsDeleted);
                if (branchId.HasValue) query = query.Where(x => x.BranchId == branchId.Value);

                if (!string.IsNullOrWhiteSpace(statusFilter)
                    && Enum.TryParse<RepairJobStatus>(statusFilter.Trim(), true, out var parsedStatus))
                {
                    query = query.Where(x => x.Status == parsedStatus);
                }

                // Mechanic-only users can only view Repair Jobs currently assigned to them.
                bool isMechanicOnly = UserSession.Roles != null
                    && UserSession.Roles.Any(r => string.Equals(r, "Mechanic", StringComparison.OrdinalIgnoreCase))
                    && !UserSession.Roles.Any(r =>
                        string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(r, "Manager", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(r, "Receptionist", StringComparison.OrdinalIgnoreCase));

                if (isMechanicOnly)
                {
                    string userEmail = (UserSession.Email ?? string.Empty).Trim().ToLowerInvariant();
                    int? selfEmpId = await db.Employees.IgnoreQueryFilters().AsNoTracking()
                        .Where(e => !e.IsDeleted && (e.UserId == UserSession.UserId || (!string.IsNullOrEmpty(userEmail) && e.Email.ToLower() == userEmail)))
                        .Select(e => (int?)e.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (!selfEmpId.HasValue)
                    {
                        return new PagedResultDto<RepairJobDto>
                        {
                            Items = new List<RepairJobDto>(),
                            TotalCount = 0,
                            PageNumber = pageNumber,
                            PageSize = pageSize
                        };
                    }

                    query = query.Where(x => x.Assignments.Any(a => a.IsCurrent && a.MechanicEmployeeId == selfEmpId.Value));
                }
                else if (mechanicEmployeeId.HasValue)
                {
                    query = query.Where(x => x.Assignments.Any(a => a.IsCurrent && a.MechanicEmployeeId == mechanicEmployeeId.Value));
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim().ToLowerInvariant();
                    query = query.Where(x =>
                        x.JobNumber.ToLower().Contains(term)
                        || x.Customer.FirstName.ToLower().Contains(term)
                        || x.Customer.LastName.ToLower().Contains(term)
                        || x.Vehicle.PlateNumber.ToLower().Contains(term));
                }

                int total = await query.CountAsync(cancellationToken);
                var rows = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip(Math.Max(0, pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken);

                var mechIds = rows
                    .Select(r => r.Assignments.FirstOrDefault(a => a.IsCurrent)?.MechanicEmployeeId)
                    .Where(id => id.HasValue)
                    .Select(id => id.Value)
                    .Distinct()
                    .ToList();

                var perfLookup = await BuildMechanicPerformanceLookupAsync(db, mechIds, cancellationToken);

                var items = rows.Select(x =>
                {
                    var currentAssignment = x.Assignments.FirstOrDefault(a => a.IsCurrent);
                    string mechName = currentAssignment?.MechanicEmployee != null
                        ? (currentAssignment.MechanicEmployee.FirstName + " " + currentAssignment.MechanicEmployee.LastName).Trim()
                        : "Unassigned";
                    string perf = currentAssignment != null && perfLookup.TryGetValue(currentAssignment.MechanicEmployeeId, out string p)
                        ? p
                        : "-";

                    return new RepairJobDto
                    {
                        Id = x.Id,
                        BranchId = x.BranchId,
                        BranchName = x.Branch != null ? x.Branch.Name : string.Empty,
                        CustomerId = x.CustomerId,
                        CustomerName = x.Customer != null ? (x.Customer.FirstName + " " + x.Customer.LastName).Trim() : string.Empty,
                        VehicleId = x.VehicleId,
                        PlateNumber = x.Vehicle != null ? x.Vehicle.PlateNumber : string.Empty,
                        VehicleSummary = x.Vehicle != null ? (x.Vehicle.Make + " " + x.Vehicle.Model).Trim() : string.Empty,
                        JobNumber = x.JobNumber,
                        ReportedIssue = x.ReportedIssue,
                        InspectionNotes = x.InspectionNotes,
                        Status = x.Status.ToString(),
                        EstimatedCost = x.EstimatedCost,
                        TotalCost = x.TotalCost,
                        AssignedMechanicName = mechName,
                        AssignedMechanicPerformance = perf,
                        IsDeleted = x.IsDeleted,
                        CreatedAt = x.CreatedAt
                    };
                }).ToList();

                return new PagedResultDto<RepairJobDto>
                {
                    Items = items,
                    TotalCount = total,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch { return null; }
        }

        private static async Task<Dictionary<int, string>> BuildMechanicPerformanceLookupAsync(
            LocalDbContext db,
            List<int> mechanicIds,
            CancellationToken ct)
        {
            var result = new Dictionary<int, string>();
            if (mechanicIds == null || mechanicIds.Count == 0) return result;

            var assignments = await db.RepairJobAssignments
                .Include(a => a.RepairJob)
                .AsNoTracking()
                .Where(a => mechanicIds.Contains(a.MechanicEmployeeId) && a.RepairJob.Status != RepairJobStatus.Cancelled)
                .Select(a => new { a.MechanicEmployeeId, a.RepairJobId, a.RepairJob.Status })
                .ToListAsync(ct);

            var jobIds = assignments.Select(a => a.RepairJobId).Distinct().ToList();
            var ratingsByJob = await db.CustomerFeedback
                .AsNoTracking()
                .Where(f => f.RepairJobId.HasValue && jobIds.Contains(f.RepairJobId.Value) && f.Rating.HasValue)
                .GroupBy(f => f.RepairJobId.Value)
                .Select(g => new { JobId = g.Key, AvgRating = g.Average(x => (double)x.Rating.Value) })
                .ToDictionaryAsync(x => x.JobId, x => x.AvgRating, ct);

            foreach (int mechId in mechanicIds)
            {
                var mechJobs = assignments.Where(a => a.MechanicEmployeeId == mechId).ToList();
                int totalJobs = mechJobs.Count;
                if (totalJobs == 0)
                {
                    result[mechId] = "New";
                    continue;
                }

                int completed = mechJobs.Count(a => a.Status == RepairJobStatus.Completed);
                double rate = Math.Round((double)completed / totalJobs * 100.0, 0);

                var mechRatings = mechJobs
                    .Select(a => a.RepairJobId)
                    .Distinct()
                    .Where(jid => ratingsByJob.ContainsKey(jid))
                    .Select(jid => ratingsByJob[jid])
                    .ToList();

                double? avgRating = mechRatings.Count > 0 ? Math.Round(mechRatings.Average(), 1) : (double?)null;

                string tier;
                if (rate >= 85 && (!avgRating.HasValue || avgRating.Value >= 4.2)) tier = "Top Performer";
                else if (rate >= 65 && (!avgRating.HasValue || avgRating.Value >= 3.5)) tier = "Good";
                else if (rate >= 40) tier = "Average";
                else tier = "Needs Attention";

                result[mechId] = avgRating.HasValue
                    ? string.Format("{0} ({1:0}% \u2022 {2:0.0}\u2605)", tier, rate, avgRating.Value)
                    : string.Format("{0} ({1:0}% \u2022 {2}/{3})", tier, rate, completed, totalJobs);
            }

            return result;
        }

        public async Task<bool> AssignMechanicLocalAsync(
            int repairJobId,
            int mechanicEmployeeId,
            string notes,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                var job = await db.RepairJobs.FirstOrDefaultAsync(x => x.Id == repairJobId, cancellationToken);
                if (job == null) return false;

                var existing = await db.RepairJobAssignments
                    .Where(a => a.RepairJobId == repairJobId && a.IsCurrent)
                    .ToListAsync(cancellationToken);
                foreach (var old in existing) old.IsCurrent = false;

                db.RepairJobAssignments.Add(new RepairJobAssignment
                {
                    RepairJobId = repairJobId,
                    MechanicEmployeeId = mechanicEmployeeId,
                    AssignedAt = DateTime.UtcNow,
                    IsCurrent = true,
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                    CreatedBy = UserSession.UserId
                });

                if (job.Status == RepairJobStatus.Pending)
                    job.Status = RepairJobStatus.Assigned;
                job.UpdatedBy = UserSession.UserId;

                await db.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        public async Task<decimal?> AddServiceLocalAsync(
            int repairJobId,
            string serviceCategory,
            string serviceName,
            int quantity,
            decimal unitPrice,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return null;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                var job = await db.RepairJobs
                    .Include(j => j.Services)
                    .FirstOrDefaultAsync(x => x.Id == repairJobId, cancellationToken);
                if (job == null) return null;

                int qty = Math.Max(1, quantity);
                decimal lineTotal = qty * unitPrice;

                var svc = new RepairJobService
                {
                    SyncId = Guid.NewGuid(),
                    RepairJobId = repairJobId,
                    ServiceCategory = string.IsNullOrWhiteSpace(serviceCategory) ? "General" : serviceCategory.Trim(),
                    ServiceName = (serviceName ?? string.Empty).Trim(),
                    Quantity = qty,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal,
                    CreatedBy = UserSession.UserId
                };
                db.RepairJobServices.Add(svc);

                decimal existingServicesTotal = job.Services.Where(s => !s.IsDeleted).Sum(s => s.LineTotal);
                if (existingServicesTotal == 0m && job.TotalCost > 0m)
                    job.TotalCost += lineTotal;
                else
                    job.TotalCost = existingServicesTotal + lineTotal;

                job.UpdatedBy = UserSession.UserId;
                await db.SaveChangesAsync(cancellationToken);

                await AddOutboxAsync(db, job, "Update", cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return job.TotalCost;
            }
            catch { return null; }
        }

        public async Task<List<RepairJobServiceItemDto>> GetServicesLocalAsync(
            int repairJobId,
            CancellationToken cancellationToken = default)
        {
            var result = new List<RepairJobServiceItemDto>();
            if (string.IsNullOrWhiteSpace(ConnectionString)) return result;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return result;

                return await db.RepairJobServices.AsNoTracking()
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
                    .ToListAsync(cancellationToken);
            }
            catch { return result; }
        }

        public async Task<bool> UpdateStatusLocalAsync(
            int repairJobId,
            int newStatus,
            string remarks,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                var job = await db.RepairJobs.FirstOrDefaultAsync(x => x.Id == repairJobId, cancellationToken);
                if (job == null) return false;

                var target = (RepairJobStatus)newStatus;
                job.Status = target;
                if (target == RepairJobStatus.InProgress && !job.StartedAt.HasValue)
                    job.StartedAt = DateTime.UtcNow;
                if (target == RepairJobStatus.Completed)
                    job.CompletedAt = DateTime.UtcNow;
                if (!string.IsNullOrWhiteSpace(remarks))
                {
                    job.InspectionNotes = string.IsNullOrWhiteSpace(job.InspectionNotes)
                        ? remarks.Trim()
                        : job.InspectionNotes + "\n[" + target + "] " + remarks.Trim();
                }
                job.UpdatedBy = UserSession.UserId;

                await AddOutboxAsync(db, job, "Update", cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        public async Task<List<MechanicWorkloadDetailDto>> GetMechanicWorkloadsLocalAsync(
            int? branchId = null,
            CancellationToken cancellationToken = default)
        {
            var result = new List<MechanicWorkloadDetailDto>();
            if (string.IsNullOrWhiteSpace(ConnectionString)) return result;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return result;

                var mq = db.Employees.Include(e => e.Branch).AsNoTracking()
                    .Where(e => !e.IsDeleted && e.IsActive && e.Position.ToLower().Contains("mechanic"));
                if (branchId.HasValue) mq = mq.Where(e => e.BranchId == branchId.Value);

                var mechanics = await mq.OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ToListAsync(cancellationToken);
                if (mechanics.Count == 0) return result;

                var mechIds = mechanics.Select(m => m.Id).ToList();
                var assignments = await db.RepairJobAssignments
                    .Include(a => a.RepairJob)
                    .AsNoTracking()
                    .Where(a => mechIds.Contains(a.MechanicEmployeeId) && !a.RepairJob.IsDeleted)
                    .Select(a => new { a.MechanicEmployeeId, a.RepairJobId, a.IsCurrent, a.RepairJob.Status })
                    .ToListAsync(cancellationToken);

                var jobIds = assignments.Select(a => a.RepairJobId).Distinct().ToList();
                var ratingsByJob = await db.CustomerFeedback.AsNoTracking()
                    .Where(f => !f.IsDeleted && f.RepairJobId.HasValue && jobIds.Contains(f.RepairJobId.Value) && f.Rating.HasValue)
                    .GroupBy(f => f.RepairJobId.Value)
                    .Select(g => new { JobId = g.Key, Avg = g.Average(x => (double)x.Rating.Value) })
                    .ToDictionaryAsync(x => x.JobId, x => x.Avg, cancellationToken);

                foreach (var m in mechanics)
                {
                    var mJobs = assignments.Where(a => a.MechanicEmployeeId == m.Id && a.Status != RepairJobStatus.Cancelled).ToList();
                    int active = mJobs.Count(a => a.IsCurrent && a.Status != RepairJobStatus.Completed);
                    int completed = mJobs.Count(a => a.Status == RepairJobStatus.Completed);
                    int total = mJobs.Count;
                    double rate = total > 0 ? Math.Round((double)completed / total * 100.0, 0) : 0.0;

                    var mRatings = mJobs.Select(a => a.RepairJobId).Distinct()
                        .Where(jid => ratingsByJob.ContainsKey(jid))
                        .Select(jid => ratingsByJob[jid])
                        .ToList();
                    double? avgRating = mRatings.Count > 0 ? Math.Round(mRatings.Average(), 1) : (double?)null;

                    string indicator;
                    if (total == 0) indicator = "New";
                    else if (rate >= 85 && (!avgRating.HasValue || avgRating.Value >= 4.2)) indicator = string.Format("Top Performer ({0:0}%)", rate);
                    else if (rate >= 65 && (!avgRating.HasValue || avgRating.Value >= 3.5)) indicator = string.Format("Good ({0:0}%)", rate);
                    else if (rate >= 40) indicator = string.Format("Average ({0:0}%)", rate);
                    else indicator = string.Format("Needs Attention ({0:0}%)", rate);

                    result.Add(new MechanicWorkloadDetailDto
                    {
                        EmployeeId = m.Id,
                        FullName = (m.FirstName + " " + m.LastName).Trim(),
                        BranchName = m.Branch != null ? m.Branch.Name : string.Empty,
                        Specialization = string.IsNullOrWhiteSpace(m.Specialization) ? "General Automotive" : m.Specialization,
                        ActiveAssignedJobs = active,
                        CompletedJobs = completed,
                        CompletionRate = rate,
                        AverageRating = avgRating,
                        PerformanceIndicator = indicator,
                        Availability = active >= 3 ? "Busy" : "Available"
                    });
                }

                return result;
            }
            catch { return result; }
        }

        public async Task<JobDiscountEligibilityResponseDto> GetEligibleDiscountsLocalAsync(
            int repairJobId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return null;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return null;

                var job = await db.RepairJobs
                    .Include(j => j.Customer)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(j => j.Id == repairJobId, cancellationToken);
                if (job == null) return null;

                int completedVisits = await db.RepairJobs.AsNoTracking()
                    .CountAsync(j => !j.IsDeleted && j.CustomerId == job.CustomerId && j.Status == RepairJobStatus.Completed, cancellationToken);

                var now = DateTime.UtcNow;
                var promos = await db.DiscountPromotions.AsNoTracking()
                    .Where(d => !d.IsDeleted && d.IsActive && d.ApprovalStatus == "Approved"
                        && d.ValidFrom <= now && (!d.ValidUntil.HasValue || d.ValidUntil.Value >= now))
                    .OrderByDescending(d => d.CreatedAt)
                    .ToListAsync(cancellationToken);

                var items = new List<DiscountEligibilityItemDto>();
                foreach (var d in promos)
                {
                    bool eligible = true;
                    string reason = "Customer qualifies for this promotion.";

                    if (d.MinimumSpend.HasValue && job.TotalCost < d.MinimumSpend.Value)
                    {
                        eligible = false;
                        reason = string.Format("Minimum spend of \u20B1{0:N2} required (current job total: \u20B1{1:N2}).",
                            d.MinimumSpend.Value, job.TotalCost);
                    }

                    bool isPercent = string.Equals(d.DiscountType, "Percentage", StringComparison.OrdinalIgnoreCase);
                    decimal estimated = isPercent
                        ? Math.Round(job.TotalCost * (d.DiscountValue / 100m), 2)
                        : Math.Min(job.TotalCost, d.DiscountValue);

                    items.Add(new DiscountEligibilityItemDto
                    {
                        DiscountId = d.Id,
                        PromoCode = d.PromoCode,
                        Name = d.Name,
                        DiscountDisplay = isPercent ? (d.DiscountValue.ToString("0.##") + "%") : ("\u20B1" + d.DiscountValue.ToString("N2")),
                        EligibilityCriteria = d.EligibilityCriteria ?? "All Customers",
                        IsEligible = eligible,
                        Reason = reason,
                        EstimatedDiscountAmount = eligible ? estimated : 0m
                    });
                }

                return new JobDiscountEligibilityResponseDto
                {
                    RepairJobId = job.Id,
                    JobNumber = job.JobNumber,
                    CustomerName = job.Customer != null ? (job.Customer.FirstName + " " + job.Customer.LastName).Trim() : string.Empty,
                    CompletedVisits = completedVisits,
                    LoyaltyPointsBalance = 0,
                    JobTotalCost = job.TotalCost,
                    Promotions = items
                };
            }
            catch { return null; }
        }

        public async Task<ApplyDiscountResponseDto> ApplyDiscountLocalAsync(
            int repairJobId,
            int discountId,
            string remarks,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return null;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                var job = await db.RepairJobs.FirstOrDefaultAsync(j => j.Id == repairJobId, cancellationToken);
                var promo = await db.DiscountPromotions.AsNoTracking().FirstOrDefaultAsync(d => d.Id == discountId, cancellationToken);
                if (job == null || promo == null) return null;

                bool isPercent = string.Equals(promo.DiscountType, "Percentage", StringComparison.OrdinalIgnoreCase);
                decimal discountAmount = isPercent
                    ? Math.Round(job.TotalCost * (promo.DiscountValue / 100m), 2)
                    : Math.Min(job.TotalCost, promo.DiscountValue);

                job.TotalCost = Math.Max(0m, job.TotalCost - discountAmount);
                string note = string.Format("[Discount {0} -\u20B1{1:N2}]{2}",
                    promo.PromoCode, discountAmount, string.IsNullOrWhiteSpace(remarks) ? string.Empty : " " + remarks.Trim());
                job.InspectionNotes = string.IsNullOrWhiteSpace(job.InspectionNotes) ? note : job.InspectionNotes + "\n" + note;
                job.UpdatedBy = UserSession.UserId;

                await AddOutboxAsync(db, job, "Update", cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                return new ApplyDiscountResponseDto
                {
                    PromoCode = promo.PromoCode,
                    JobNumber = job.JobNumber,
                    DiscountAmount = discountAmount,
                    UpdatedTotalCost = job.TotalCost
                };
            }
            catch { return null; }
        }

        public async Task<bool> CreateAsync(
            int branchId,
            int customerId,
            int vehicleId,
            string reportedIssue,
            string inspectionNotes,
            decimal estimatedCost,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
                var job = new RepairJob
                {
                    BranchId = branchId,
                    CustomerId = customerId,
                    VehicleId = vehicleId,
                    JobNumber = "LOCAL-RJ-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant(),
                    ReportedIssue = reportedIssue.Trim(),
                    InspectionNotes = string.IsNullOrWhiteSpace(inspectionNotes) ? null : inspectionNotes.Trim(),
                    Status = RepairJobStatus.Pending,
                    EstimatedCost = estimatedCost,
                    TotalCost = estimatedCost,
                    CreatedBy = UserSession.UserId
                };
                db.RepairJobs.Add(job);
                if (!await AddOutboxAsync(db, job, "Create", cancellationToken)) return false;
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        public async Task<bool> UpdateAsync(
            int id,
            string reportedIssue,
            string inspectionNotes,
            decimal estimatedCost,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
                var job = await db.RepairJobs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
                if (job == null) return false;
                job.ReportedIssue = reportedIssue.Trim();
                job.InspectionNotes = string.IsNullOrWhiteSpace(inspectionNotes) ? null : inspectionNotes.Trim();
                job.EstimatedCost = estimatedCost;
                job.UpdatedBy = UserSession.UserId;
                if (!await AddOutboxAsync(db, job, "Update", cancellationToken)) return false;
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        public static async Task<bool> ApplyCloudChangesAsync(
            IEnumerable<RepairJobSyncRecord> changes,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection)) return false;
            try
            {
                await using var db = new LocalRepairJobStore().CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

                foreach (var change in changes)
                {
                    bool hasPendingLocalChange = await db.SyncOutbox
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.EntitySyncId == change.SyncId
                                && x.Status == SyncStatus.Pending,
                            cancellationToken);
                    if (hasPendingLocalChange) continue;

                    var customer = await db.Customers.FirstOrDefaultAsync(
                        x => x.SyncId == change.CustomerSyncId,
                        cancellationToken);
                    var vehicle = await db.Vehicles.IgnoreQueryFilters().FirstOrDefaultAsync(
                        x => x.SyncId == change.VehicleSyncId,
                        cancellationToken);
                    if (customer == null || vehicle == null) continue;

                    string jobNo = change.JobNumber ?? string.Empty;
                    var job = await db.RepairJobs
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.SyncId == change.SyncId, cancellationToken);
                    if (job == null && !string.IsNullOrWhiteSpace(jobNo))
                    {
                        job = await db.RepairJobs
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.JobNumber == jobNo, cancellationToken);
                        if (job != null && change.SyncId != Guid.Empty)
                            job.SyncId = change.SyncId;
                    }
                    if (job == null)
                    {
                        job = new RepairJob { SyncId = change.SyncId };
                        db.RepairJobs.Add(job);
                    }

                    if (!Enum.TryParse<RepairJobStatus>(change.Status, true, out var status))
                        status = RepairJobStatus.Pending;

                    bool branchExists = await db.Branches.IgnoreQueryFilters()
                        .AnyAsync(b => b.Id == change.BranchId, cancellationToken);
                    int resolvedBranchId = branchExists
                        ? change.BranchId
                        : (await db.Branches.IgnoreQueryFilters().Select(b => b.Id).FirstOrDefaultAsync(cancellationToken));
                    if (resolvedBranchId <= 0) resolvedBranchId = 1;

                    job.BranchId = resolvedBranchId;
                    job.CustomerId = customer.Id;
                    job.VehicleId = vehicle.Id;
                    job.JobNumber = jobNo;
                    job.ReportedIssue = change.ReportedIssue ?? string.Empty;
                    job.InspectionNotes = change.InspectionNotes;
                    job.Status = status;
                    job.EstimatedCost = change.EstimatedCost;
                    job.TotalCost = change.TotalCost;
                    job.StartedAt = change.StartedAt;
                    job.CompletedAt = change.CompletedAt;
                    job.IsDeleted = change.IsDeleted;
                    job.LastSyncedAt = change.UpdatedAt ?? DateTime.UtcNow;
                }

                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        private static async Task<bool> AddOutboxAsync(
            LocalDbContext db,
            RepairJob job,
            string operation,
            CancellationToken cancellationToken)
        {
            var relationships = await db.RepairJobs
                .Where(x => x.SyncId == job.SyncId)
                .Select(x => new
                {
                    CustomerSyncId = x.Customer.SyncId,
                    VehicleSyncId = x.Vehicle.SyncId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (relationships == null)
            {
                var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == job.CustomerId, cancellationToken);
                var vehicle = await db.Vehicles.FirstOrDefaultAsync(x => x.Id == job.VehicleId, cancellationToken);
                if (customer == null || vehicle == null) return false;
                relationships = new
                {
                    CustomerSyncId = customer.SyncId,
                    VehicleSyncId = vehicle.SyncId
                };
            }

            db.SyncOutbox.Add(new SyncOutbox
            {
                EventId = Guid.NewGuid(),
                EntityName = "repair-jobs",
                EntitySyncId = job.SyncId,
                Operation = operation,
                PayloadJson = JsonSerializer.Serialize(new
                {
                    job.SyncId,
                    job.BranchId,
                    relationships.CustomerSyncId,
                    relationships.VehicleSyncId,
                    job.JobNumber,
                    job.ReportedIssue,
                    job.InspectionNotes,
                    Status = job.Status.ToString(),
                    job.EstimatedCost,
                    job.TotalCost,
                    job.StartedAt,
                    job.CompletedAt,
                    job.IsDeleted
                }),
                Status = SyncStatus.Pending,
                OccurredAt = DateTime.UtcNow,
                CreatedBy = UserSession.UserId
            });
            return true;
        }

        private LocalDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;
            return new LocalDbContext(options);
        }
    }
}
#endif
