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
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Entities.Tenant.Vehicles;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public sealed class LocalVehicleStore
    {
        private string ConnectionString => AppSettings.LocalDatabaseConnection;

        public async Task<PagedResultDto<VehicleDto>> TryGetPagedAsync(
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived,
            int? branchId,
            string vehicleType,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return null;
            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return null;

                var query = db.Vehicles
                    .IgnoreQueryFilters()
                    .Include(x => x.Customer)
                    .ThenInclude(x => x.Branch)
                    .AsNoTracking()
                    .AsQueryable();

                if (!includeArchived) query = query.Where(x => !x.IsDeleted);
                if (branchId.HasValue) query = query.Where(x => x.Customer.BranchId == branchId.Value);
                if (!string.IsNullOrWhiteSpace(vehicleType))
                    query = query.Where(x => x.VehicleType == vehicleType);
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim().ToLowerInvariant();
                    query = query.Where(x =>
                        x.PlateNumber.ToLower().Contains(term)
                        || x.Make.ToLower().Contains(term)
                        || x.Model.ToLower().Contains(term));
                }

                int total = await query.CountAsync(cancellationToken);
                var items = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip(Math.Max(0, pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(x => new VehicleDto
                    {
                        Id = x.Id,
                        CustomerId = x.CustomerId,
                        CustomerName = (x.Customer.FirstName + " " + x.Customer.LastName).Trim(),
                        PlateNumber = x.PlateNumber,
                        Make = x.Make,
                        Model = x.Model,
                        Year = x.Year,
                        VehicleType = x.VehicleType,
                        Color = x.Color,
                        IsActive = x.IsActive,
                        IsDeleted = x.IsDeleted
                    })
                    .ToListAsync(cancellationToken);

                return new PagedResultDto<VehicleDto>
                {
                    Items = items,
                    TotalCount = total,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch { return null; }
        }

        public Task<bool> CreateAsync(
            int customerId,
            string plateNumber,
            string make,
            string model,
            int year,
            string vehicleType,
            string color,
            CancellationToken cancellationToken = default)
        {
            return ExecuteMutationAsync(new Vehicle
            {
                CustomerId = customerId,
                PlateNumber = plateNumber.Trim(),
                Make = make.Trim(),
                Model = model.Trim(),
                Year = year,
                VehicleType = string.IsNullOrWhiteSpace(vehicleType) ? "Sedan" : vehicleType.Trim(),
                Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim(),
                IsActive = true
            }, "Create", cancellationToken);
        }

        public async Task<bool> UpdateAsync(
            int id,
            int customerId,
            string plateNumber,
            string make,
            string model,
            int year,
            string vehicleType,
            string color,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
                var entity = await db.Vehicles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
                if (entity == null) return false;

                entity.CustomerId = customerId;
                entity.PlateNumber = plateNumber.Trim();
                entity.Make = make.Trim();
                entity.Model = model.Trim();
                entity.Year = year;
                entity.VehicleType = string.IsNullOrWhiteSpace(vehicleType) ? "Sedan" : vehicleType.Trim();
                entity.Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
                entity.IsActive = isActive;
                entity.UpdatedBy = UserSession.UserId;
                if (!await AddOutboxAsync(db, entity, "Update", cancellationToken))
                    return false;
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        public Task<bool> SoftDeleteAsync(int id, CancellationToken ct = default) =>
            ChangeDeleteStateAsync(id, true, ct);

        public Task<bool> RestoreAsync(int id, CancellationToken ct = default) =>
            ChangeDeleteStateAsync(id, false, ct);

        public static async Task<bool> ApplyCloudChangesAsync(
            IEnumerable<VehicleSyncRecord> changes,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection)) return false;
            try
            {
                await using var db = new LocalVehicleStore().CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
                foreach (var change in changes)
                {
                    bool hasPendingLocalChange = await db.SyncOutbox
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.EntitySyncId == change.SyncId
                                && x.Status == SyncStatus.Pending,
                            cancellationToken);
                    if (hasPendingLocalChange)
                    {
                        bool conflictExists = await db.SyncConflicts.AnyAsync(
                            x => x.EntityName == "vehicles"
                                && x.EntitySyncId == change.SyncId
                                && !x.IsResolved,
                            cancellationToken);
                        if (!conflictExists)
                        {
                            var localEntity = await db.Vehicles
                                .IgnoreQueryFilters()
                                .AsNoTracking()
                                .FirstOrDefaultAsync(
                                    x => x.SyncId == change.SyncId,
                                    cancellationToken);
                            db.SyncConflicts.Add(new SyncConflict
                            {
                                EventId = Guid.NewGuid(),
                                EntityName = "vehicles",
                                EntitySyncId = change.SyncId,
                                LocalPayloadJson = JsonSerializer.Serialize(localEntity),
                                CloudPayloadJson = JsonSerializer.Serialize(change),
                                ConflictReason = "Cloud change received while a local change is pending.",
                                IsResolved = false,
                                CreatedBy = UserSession.UserId
                            });
                        }
                        continue;
                    }

                    var localCustomer = change.CustomerSyncId != Guid.Empty
                        ? await db.Customers.IgnoreQueryFilters().FirstOrDefaultAsync(
                            x => x.SyncId == change.CustomerSyncId,
                            cancellationToken)
                        : await db.Customers.IgnoreQueryFilters().FirstOrDefaultAsync(
                            x => x.Id == change.CustomerId,
                            cancellationToken);
                    if (localCustomer == null) continue;

                    string plate = change.PlateNumber ?? string.Empty;
                    var entity = await db.Vehicles.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.SyncId == change.SyncId, cancellationToken);
                    if (entity == null && !string.IsNullOrWhiteSpace(plate))
                    {
                        entity = await db.Vehicles.IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.PlateNumber == plate, cancellationToken);
                        if (entity != null && change.SyncId != Guid.Empty)
                            entity.SyncId = change.SyncId;
                    }
                    if (entity == null)
                    {
                        entity = new Vehicle { SyncId = change.SyncId };
                        db.Vehicles.Add(entity);
                    }

                    entity.CustomerId = localCustomer.Id;
                    entity.PlateNumber = plate;
                    entity.Make = change.Make ?? string.Empty;
                    entity.Model = change.Model ?? string.Empty;
                    entity.Year = change.Year;
                    entity.VehicleType = change.VehicleType ?? "Sedan";
                    entity.Color = change.Color;
                    entity.Vin = change.Vin;
                    entity.Mileage = change.Mileage;
                    entity.IsActive = change.IsActive;
                    entity.IsDeleted = change.IsDeleted;
                    entity.LastSyncedAt = change.UpdatedAt ?? DateTime.UtcNow;
                }
                await db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return true;
            }
            catch { return false; }
        }

        private async Task<bool> ChangeDeleteStateAsync(int id, bool deleted, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                var entity = await db.Vehicles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                if (entity == null) return false;
                entity.IsDeleted = deleted;
                entity.DeletedAt = deleted ? DateTime.UtcNow : null;
                entity.DeletedBy = deleted ? UserSession.UserId : null;
                entity.UpdatedBy = UserSession.UserId;
                if (!await AddOutboxAsync(db, entity, deleted ? "SoftDelete" : "Restore", ct))
                    return false;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            catch { return false; }
        }

        private async Task<bool> ExecuteMutationAsync(Vehicle entity, string operation, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                entity.CreatedBy = UserSession.UserId;
                db.Vehicles.Add(entity);
                if (!await AddOutboxAsync(db, entity, operation, ct))
                    return false;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            catch { return false; }
        }

        private static async Task<bool> AddOutboxAsync(
            LocalDbContext db,
            Vehicle entity,
            string operation,
            CancellationToken cancellationToken)
        {
            var customerSyncId = await db.Customers
                .Where(x => x.Id == entity.CustomerId)
                .Select(x => (Guid?)x.SyncId)
                .FirstOrDefaultAsync(cancellationToken);
            if (!customerSyncId.HasValue) return false;

            db.SyncOutbox.Add(new SyncOutbox
            {
                EventId = Guid.NewGuid(),
                EntityName = "vehicles",
                EntitySyncId = entity.SyncId,
                Operation = operation,
                PayloadJson = JsonSerializer.Serialize(new
                {
                    entity.SyncId,
                    entity.CustomerId,
                    CustomerSyncId = customerSyncId.Value,
                    entity.PlateNumber,
                    entity.Make,
                    entity.Model,
                    entity.Year,
                    entity.VehicleType,
                    entity.Color,
                    entity.Vin,
                    entity.Mileage,
                    entity.IsActive,
                    entity.IsDeleted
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
