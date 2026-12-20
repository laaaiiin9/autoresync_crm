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
                    .AsNoTracking()
                    .AsQueryable();

                if (!includeArchived) query = query.Where(x => !x.IsDeleted);
                if (branchId.HasValue) query = query.Where(x => x.BranchId == branchId.Value);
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
                var items = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip(Math.Max(0, pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(x => new RepairJobDto
                    {
                        Id = x.Id,
                        BranchId = x.BranchId,
                        BranchName = x.Branch.Name,
                        CustomerId = x.CustomerId,
                        CustomerName = (x.Customer.FirstName + " " + x.Customer.LastName).Trim(),
                        VehicleId = x.VehicleId,
                        PlateNumber = x.Vehicle.PlateNumber,
                        VehicleSummary = x.Vehicle.Make + " " + x.Vehicle.Model,
                        JobNumber = x.JobNumber,
                        ReportedIssue = x.ReportedIssue,
                        InspectionNotes = x.InspectionNotes,
                        Status = x.Status.ToString(),
                        EstimatedCost = x.EstimatedCost,
                        TotalCost = x.TotalCost,
                        IsDeleted = x.IsDeleted
                    })
                    .ToListAsync(cancellationToken);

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
                    var vehicle = await db.Vehicles.FirstOrDefaultAsync(
                        x => x.SyncId == change.VehicleSyncId,
                        cancellationToken);
                    if (customer == null || vehicle == null) return false;

                    var job = await db.RepairJobs
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.SyncId == change.SyncId, cancellationToken);
                    if (job == null)
                    {
                        job = new RepairJob { SyncId = change.SyncId };
                        db.RepairJobs.Add(job);
                    }

                    if (!Enum.TryParse<RepairJobStatus>(change.Status, true, out var status))
                        return false;

                    job.BranchId = change.BranchId;
                    job.CustomerId = customer.Id;
                    job.VehicleId = vehicle.Id;
                    job.JobNumber = change.JobNumber ?? string.Empty;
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
