#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.Controls.Modals;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public sealed class LocalCustomerCreationResult
    {
        public bool Succeeded { get; set; }
        public int CustomerId { get; set; }
        public Guid CustomerSyncId { get; set; }
        public string CustomerCode { get; set; }
    }

    public sealed class LocalCustomerStore
    {
        private string ConnectionString => AppSettings.LocalDatabaseConnection;

        public async Task<PagedResultDto<CustomerDto>> TryGetPagedAsync(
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

                var query = db.Customers
                    .IgnoreQueryFilters()
                    .Include(x => x.Branch)
                    .AsNoTracking()
                    .AsQueryable();

                if (!includeArchived) query = query.Where(x => !x.IsDeleted);
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim().ToLowerInvariant();
                    query = query.Where(x =>
                        x.FirstName.ToLower().Contains(term)
                        || x.LastName.ToLower().Contains(term)
                        || x.CustomerCode.ToLower().Contains(term)
                        || (x.Email != null && x.Email.ToLower().Contains(term)));
                }

                if (branchId.HasValue)
                    query = query.Where(x => x.BranchId == branchId.Value);

                var total = await query.CountAsync(cancellationToken);
                var items = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip(Math.Max(0, pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(x => new CustomerDto
                    {
                        Id = x.Id,
                        BranchId = x.BranchId,
                        BranchName = x.Branch.Name,
                        CustomerCode = x.CustomerCode,
                        FirstName = x.FirstName,
                        LastName = x.LastName,
                        Email = x.Email,
                        ContactNumber = x.ContactNumber,
                        Address = x.Address,
                        IsActive = x.IsActive,
                        IsDeleted = x.IsDeleted,
                        CreatedAt = x.CreatedAt
                    })
                    .ToListAsync(cancellationToken);

                return new PagedResultDto<CustomerDto>
                {
                    Items = items,
                    TotalCount = total,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch
            {
                // A missing/uninitialized local schema falls back to the
                // existing API path until local provisioning completes.
                return null;
            }
        }

        public async Task<List<LookupItem>> GetLookupAsync(
            CancellationToken cancellationToken = default)
        {
            var result = new List<LookupItem>();
            if (string.IsNullOrWhiteSpace(ConnectionString)) return result;

            try
            {
                await using var db = CreateContext();
                if (!await db.Database.CanConnectAsync(cancellationToken)) return result;

                return await db.Customers
                    .Where(x => !x.IsDeleted && x.IsActive)
                    .OrderBy(x => x.LastName)
                    .ThenBy(x => x.FirstName)
                    .Select(x => new LookupItem
                    {
                        Value = x.Id.ToString(),
                        Label = (x.FirstName + " " + x.LastName).Trim()
                    })
                    .ToListAsync(cancellationToken);
            }
            catch
            {
                return result;
            }
        }

        public Task<bool> CreateAsync(
            int branchId,
            string customerCode,
            string firstName,
            string lastName,
            string contactNumber,
            string email,
            string address,
            CancellationToken cancellationToken = default)
        {
            return ExecuteMutationAsync(
                new Customer
                {
                    BranchId = branchId,
                    CustomerCode = string.IsNullOrWhiteSpace(customerCode)
                        ? "LOCAL-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant()
                        : customerCode.Trim(),
                    FirstName = firstName.Trim(),
                    LastName = lastName.Trim(),
                    ContactNumber = contactNumber.Trim(),
                    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                    Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
                    IsActive = true
                },
                "Create",
                cancellationToken);
        }

        public Task<bool> CreateFromInquiryAsync(
            int branchId,
            string contactName,
            string contactNumber,
            string email,
            CancellationToken cancellationToken = default)
        {
            var parts = (contactName ?? string.Empty)
                .Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);

            return CreateAsync(
                branchId,
                string.Empty,
                parts.Length > 0 ? parts[0] : contactName,
                parts.Length > 1 ? parts[1] : "-",
                contactNumber,
                email,
                null,
                cancellationToken);
        }

        public async Task<LocalCustomerCreationResult> ConvertInquiryToCustomerAsync(
            Guid inquirySyncId,
            int branchId,
            string contactName,
            string contactNumber,
            string email,
            string customerCode,
            int inquiryId = 0,
            CancellationToken cancellationToken = default)
        {
            var result = new LocalCustomerCreationResult();
            if ((inquirySyncId == Guid.Empty && inquiryId <= 0) || string.IsNullOrWhiteSpace(ConnectionString))
                return result;

            try
            {
                var parts = (contactName ?? string.Empty)
                    .Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);

                await using var db = CreateContext();
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

                var inquiry = inquirySyncId != Guid.Empty
                    ? await db.CustomerInquiries.FirstOrDefaultAsync(x => x.SyncId == inquirySyncId, cancellationToken)
                    : null;
                if (inquiry == null && inquiryId > 0)
                {
                    inquiry = await db.CustomerInquiries.FirstOrDefaultAsync(x => x.Id == inquiryId, cancellationToken);
                }

                if (inquiry != null && inquiry.CustomerId.HasValue)
                {
                    var existing = await db.Customers.IgnoreQueryFilters().AsNoTracking()
                        .FirstOrDefaultAsync(c => c.Id == inquiry.CustomerId.Value, cancellationToken);
                    result.Succeeded = true;
                    result.CustomerId = inquiry.CustomerId.Value;
                    result.CustomerSyncId = existing?.SyncId ?? Guid.Empty;
                    result.CustomerCode = existing?.CustomerCode ?? string.Empty;
                    return result;
                }

                var customer = new Customer
                {
                    SyncId = Guid.NewGuid(),
                    BranchId = branchId,
                    CustomerCode = string.IsNullOrWhiteSpace(customerCode)
                        ? "CUST-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Random.Shared.Next(1000, 9999)
                        : customerCode.Trim(),
                    FirstName = parts.Length > 0 ? parts[0] : (contactName ?? string.Empty),
                    LastName = parts.Length > 1 ? parts[1] : "-",
                    ContactNumber = contactNumber ?? string.Empty,
                    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                    IsActive = true,
                    CreatedBy = UserSession.UserId
                };

                db.Customers.Add(customer);
                await db.SaveChangesAsync(cancellationToken);

                Guid targetInquirySyncId = inquiry != null ? inquiry.SyncId : inquirySyncId;
                if (inquiry != null)
                {
                    inquiry.CustomerId = customer.Id;
                    inquiry.Status = InquiryStatus.Resolved;
                    inquiry.UpdatedBy = UserSession.UserId;
                }

                AddOutbox(db, customer, "Create");

                // The customer event is ordered first. The conversion event
                // links the cloud inquiry to the same SyncId so a retry cannot
                // create a second customer.
                if (targetInquirySyncId != Guid.Empty)
                {
                    db.SyncOutbox.Add(new SyncOutbox
                    {
                        EventId = Guid.NewGuid(),
                        EntityName = "inquiry-conversions",
                        EntitySyncId = targetInquirySyncId,
                        Operation = "Update",
                        PayloadJson = JsonSerializer.Serialize(new
                        {
                            InquirySyncId = targetInquirySyncId,
                            CustomerSyncId = customer.SyncId
                        }),
                        Status = SyncStatus.Pending,
                        OccurredAt = DateTime.UtcNow.AddMilliseconds(1),
                        CreatedBy = UserSession.UserId
                    });
                }

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                result.Succeeded = true;
                result.CustomerId = customer.Id;
                result.CustomerSyncId = customer.SyncId;
                result.CustomerCode = customer.CustomerCode;
                return result;
            }
            catch
            {
                return result;
            }
        }

        public async Task<bool> UpdateAsync(
            int id,
            int branchId,
            string customerCode,
            string firstName,
            string lastName,
            string contactNumber,
            string email,
            string address,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                var entity = await db.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
                if (entity == null) return false;

                entity.BranchId = branchId;
                entity.CustomerCode = customerCode.Trim();
                entity.FirstName = firstName.Trim();
                entity.LastName = lastName.Trim();
                entity.ContactNumber = contactNumber.Trim();
                entity.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
                entity.Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
                entity.IsActive = isActive;
                entity.UpdatedBy = UserSession.UserId;

                AddOutbox(db, entity, "Update");
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default) =>
            ChangeDeleteStateAsync(id, true, cancellationToken);

        public Task<bool> RestoreAsync(int id, CancellationToken cancellationToken = default) =>
            ChangeDeleteStateAsync(id, false, cancellationToken);

        public static async Task<bool> ApplyCloudChangesAsync(
            IEnumerable<CustomerSyncRecord> changes,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(AppSettings.LocalDatabaseConnection)) return false;

            try
            {
                await using var db = new LocalCustomerStore().CreateContext();
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

                var validBranchIds = await db.Branches.IgnoreQueryFilters()
                    .Select(b => b.Id)
                    .ToListAsync(cancellationToken);
                var branchSet = new HashSet<int>(validBranchIds);
                int fallbackBranchId = validBranchIds.Count > 0 ? validBranchIds[0] : 1;

                foreach (CustomerSyncRecord change in changes)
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
                            x => x.EntityName == "customers"
                                && x.EntitySyncId == change.SyncId
                                && !x.IsResolved,
                            cancellationToken);
                        if (!conflictExists)
                        {
                            var localEntity = await db.Customers
                                .IgnoreQueryFilters()
                                .AsNoTracking()
                                .FirstOrDefaultAsync(
                                    x => x.SyncId == change.SyncId,
                                    cancellationToken);
                            db.SyncConflicts.Add(new SyncConflict
                            {
                                EventId = Guid.NewGuid(),
                                EntityName = "customers",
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

                    string code = change.CustomerCode ?? string.Empty;
                    var entity = await db.Customers
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.SyncId == change.SyncId, cancellationToken);
                    if (entity == null && !string.IsNullOrWhiteSpace(code))
                    {
                        entity = await db.Customers
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.CustomerCode == code, cancellationToken);
                        if (entity != null && change.SyncId != Guid.Empty)
                            entity.SyncId = change.SyncId;
                    }
                    if (entity == null)
                    {
                        entity = new Customer { SyncId = change.SyncId };
                        db.Customers.Add(entity);
                    }

                    entity.BranchId = branchSet.Contains(change.BranchId) ? change.BranchId : fallbackBranchId;
                    entity.CustomerCode = code;
                    entity.FirstName = change.FirstName ?? string.Empty;
                    entity.LastName = change.LastName ?? string.Empty;
                    entity.Email = change.Email;
                    entity.ContactNumber = change.ContactNumber ?? string.Empty;
                    entity.Address = change.Address;
                    entity.IsActive = change.IsActive;
                    entity.IsDeleted = change.IsDeleted;
                    entity.LastSyncedAt = change.UpdatedAt ?? DateTime.UtcNow;
                }

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                // Local changes remain available; the next pull retries.
                return false;
            }
        }

        private async Task<bool> ChangeDeleteStateAsync(
            int id,
            bool deleted,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                var entity = await db.Customers
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
                if (entity == null) return false;

                entity.IsDeleted = deleted;
                entity.DeletedAt = deleted ? DateTime.UtcNow : null;
                entity.DeletedBy = deleted ? UserSession.UserId : null;
                entity.UpdatedBy = UserSession.UserId;

                AddOutbox(db, entity, deleted ? "SoftDelete" : "Restore");
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> ExecuteMutationAsync(
            Customer entity,
            string operation,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                await using var db = CreateContext();
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                entity.CreatedBy = UserSession.UserId;
                db.Customers.Add(entity);
                AddOutbox(db, entity, operation);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void AddOutbox(LocalDbContext db, Customer entity, string operation)
        {
            db.SyncOutbox.Add(new SyncOutbox
            {
                EventId = Guid.NewGuid(),
                EntityName = "customers",
                EntitySyncId = entity.SyncId,
                Operation = operation,
                PayloadJson = JsonSerializer.Serialize(new
                {
                    entity.SyncId,
                    entity.BranchId,
                    entity.CustomerCode,
                    entity.FirstName,
                    entity.LastName,
                    entity.Email,
                    entity.ContactNumber,
                    entity.Address,
                    entity.IsActive,
                    entity.IsDeleted
                }),
                Status = SyncStatus.Pending,
                OccurredAt = DateTime.UtcNow,
                CreatedBy = UserSession.UserId
            });
        }

        private LocalDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(ConnectionString, sql =>
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;
            return new LocalDbContext(options);
        }
    }
}
#endif
