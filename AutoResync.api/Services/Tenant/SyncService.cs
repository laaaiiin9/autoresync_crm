using System.Data;
using System.Text.Json;
using AutoResync.api.DTOs.Tenant;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Equipment;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Entities.Tenant.Retention;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class SyncService : ISyncService
{
    private readonly TenantDbContext _db;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _tenantContext;

    public SyncService(TenantDbContext db, PlatformDbContext platformDb, ITenantContext tenantContext)
    {
        _db = db;
        _platformDb = platformDb;
        _tenantContext = tenantContext;
    }

    public async Task<SyncStatusSummaryDto> GetStatusAsync(string nodeIdentifier, CancellationToken ct = default)
    {
        string node = string.IsNullOrWhiteSpace(nodeIdentifier) ? "Desktop-Local" : nodeIdentifier.Trim();
        var meta = await _db.SyncMetadata.AsNoTracking().FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        var unresolvedConflicts = await _db.SyncConflicts.AsNoTracking().CountAsync(c => !c.IsResolved, ct);
        var syncedCount = await _db.SyncInbox.AsNoTracking().CountAsync(i => i.Status == SyncStatus.Synced, ct);

        int intervalMinutes = 5;
        var setting = await _platformDb.PlatformSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingKey == "SyncIntervalMinutes", ct);
        if (setting != null && int.TryParse(setting.SettingValue, out int parsed) && parsed >= 1 && parsed <= 120)
        {
            intervalMinutes = parsed;
        }

        return new SyncStatusSummaryDto
        {
            NodeIdentifier = node,
            LastPushCheckpointUtc = meta?.LastPushCheckpointUtc,
            LastPullCheckpointUtc = meta?.LastPullCheckpointUtc,
            LastSyncStatus = meta?.LastSyncStatus ?? "NeverSynced",
            LastError = meta?.LastError,
            UnresolvedConflictsCount = unresolvedConflicts,
            TotalSyncedEventsCount = syncedCount,
            SyncIntervalMinutes = intervalMinutes
        };
    }

    public async Task<SyncPushResponseDto> PushAsync(SyncPushRequestDto request, CancellationToken ct = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            throw new ForbiddenException("A tenant context is required for synchronization.");
        }

        string node = string.IsNullOrWhiteSpace(request.NodeIdentifier) ? "Desktop-Local" : request.NodeIdentifier.Trim();
        var response = new SyncPushResponseDto { ServerTimestampUtc = DateTime.UtcNow };
        var events = request.Events ?? new List<SyncEventItemDto>();

        if (events.Count > 1000)
        {
            throw new DomainException("A synchronization batch cannot contain more than 1000 events.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            ct);

        foreach (var ev in events)
        {
            if (ev.EventId == Guid.Empty)
            {
                response.FailedCount++;
                response.Results.Add(new SyncEventResultDto { EventId = ev.EventId, Status = "Failed", Message = "Missing EventId." });
                continue;
            }

            if (ev.EntitySyncId == Guid.Empty)
            {
                response.FailedCount++;
                response.Results.Add(new SyncEventResultDto
                {
                    EventId = ev.EventId,
                    Status = "Failed",
                    Message = "Missing EntitySyncId."
                });
                continue;
            }

            var operation = string.IsNullOrWhiteSpace(ev.Operation)
                ? string.Empty
                : ev.Operation.Trim();
            if (!IsSupportedOperation(operation))
            {
                response.FailedCount++;
                response.Results.Add(new SyncEventResultDto
                {
                    EventId = ev.EventId,
                    Status = "Failed",
                    Message = "Unsupported synchronization operation."
                });
                continue;
            }

            if (string.IsNullOrWhiteSpace(ev.EntityName)
                || ev.EntityName.Trim().Length > 100
                || string.IsNullOrWhiteSpace(ev.PayloadJson)
                || !IsValidJson(ev.PayloadJson))
            {
                response.FailedCount++;
                response.Results.Add(new SyncEventResultDto
                {
                    EventId = ev.EventId,
                    Status = "Failed",
                    Message = "Invalid synchronization entity or payload."
                });
                continue;
            }

            // Idempotency guard: skip if EventId was already received
            bool alreadyExists = await _db.SyncInbox.AsNoTracking().AnyAsync(i => i.EventId == ev.EventId, ct);
            if (alreadyExists)
            {
                response.DuplicateCount++;
                response.Results.Add(new SyncEventResultDto { EventId = ev.EventId, Status = "Duplicate", Message = "Already processed." });
                continue;
            }

            // The current desktop client replays the original tenant API
            // mutation before posting this synchronization envelope. Preserve
            // that existing behavior while the agent-based business payload
            // applier is introduced.
            var replayedByApi = !string.IsNullOrWhiteSpace(ev.Endpoint);
            var applyResult = replayedByApi
                ? SyncApplyResult.AlreadyApplied
                : await TryApplyBusinessEventAsync(ev, ct);
            var inboxItem = new SyncInbox
            {
                EventId = ev.EventId,
                EntityName = ev.EntityName.Trim(),
                EntitySyncId = ev.EntitySyncId,
                Operation = operation,
                PayloadJson = ev.PayloadJson,
                Status = applyResult.Status,
                ReceivedAt = DateTime.UtcNow,
                AppliedAt = applyResult.Status == SyncStatus.Synced ? DateTime.UtcNow : null,
                ErrorMessage = applyResult.Error,
                CreatedBy = _tenantContext.UserId
            };

            _db.SyncInbox.Add(inboxItem);
            if (!replayedByApi && applyResult.Status == SyncStatus.Synced)
            {
                // Flush each applied business event inside the transaction so subsequent
                // events in the same batch (e.g. Create then Update, or Customer then Vehicle)
                // can query the newly inserted row without hitting duplicate key errors.
                await _db.SaveChangesAsync(ct);
            }
            if (applyResult.Status == SyncStatus.Conflict)
            {
                _db.SyncConflicts.Add(new SyncConflict
                {
                    EventId = ev.EventId,
                    EntityName = ev.EntityName.Trim(),
                    EntitySyncId = ev.EntitySyncId,
                    LocalPayloadJson = ev.PayloadJson,
                    CloudPayloadJson = "{}",
                    ConflictReason = applyResult.Error ?? "Cloud application conflict.",
                    IsResolved = false,
                    CreatedBy = _tenantContext.UserId
                });
                response.ConflictCount++;
            }
            else
                response.AcceptedCount++;

            response.Results.Add(new SyncEventResultDto
            {
                EventId = ev.EventId,
                Status = applyResult.Status == SyncStatus.Conflict
                    ? "Conflict"
                    : applyResult.Status == SyncStatus.Synced
                        ? "Synced"
                        : "Accepted",
                Message = applyResult.Status == SyncStatus.Conflict
                    ? applyResult.Error
                    : replayedByApi
                    ? "Recorded after the cloud API mutation was replayed."
                    : applyResult.Status == SyncStatus.Synced
                        ? "Applied to the cloud tenant database."
                        : "Recorded in cloud sync inbox for processing."
            });
        }

        var meta = await _db.SyncMetadata.FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        if (meta == null)
        {
            meta = new SyncMetadata { NodeIdentifier = node, CreatedBy = _tenantContext.UserId };
            _db.SyncMetadata.Add(meta);
        }

        meta.LastPushCheckpointUtc = response.ServerTimestampUtc;
        meta.LastSyncStatus = response.FailedCount > 0 ? "PartialSync" : "Synced";
        meta.LastError = null;
        meta.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    private static bool IsSupportedOperation(string operation) =>
        operation.Equals("Create", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("Insert", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("Update", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("Delete", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("SoftDelete", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("Restore", StringComparison.OrdinalIgnoreCase)
        || operation.Equals("Archive", StringComparison.OrdinalIgnoreCase);

    private static bool IsValidJson(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.ValueKind is JsonValueKind.Object
                or JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private async Task<SyncApplyResult> TryApplyBusinessEventAsync(
        SyncEventItemDto ev,
        CancellationToken cancellationToken)
    {
        if (ev.EntityName.Equals("vehicles", StringComparison.OrdinalIgnoreCase))
            return await TryApplyVehicleEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("repair-jobs", StringComparison.OrdinalIgnoreCase))
            return await TryApplyRepairJobEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("inquiry-conversions", StringComparison.OrdinalIgnoreCase))
            return await TryApplyInquiryConversionEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("branches", StringComparison.OrdinalIgnoreCase))
            return await TryApplyBranchEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("inquiries", StringComparison.OrdinalIgnoreCase))
            return await TryApplyInquiryEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("equipment", StringComparison.OrdinalIgnoreCase))
            return await TryApplyEquipmentEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("feedback", StringComparison.OrdinalIgnoreCase))
            return await TryApplyFeedbackEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("payments", StringComparison.OrdinalIgnoreCase))
            return await TryApplyPaymentEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("loyalty-programs", StringComparison.OrdinalIgnoreCase))
            return await TryApplyLoyaltyProgramEventAsync(ev, cancellationToken);
        if (ev.EntityName.Equals("discounts", StringComparison.OrdinalIgnoreCase))
            return await TryApplyDiscountEventAsync(ev, cancellationToken);

        if (!ev.EntityName.Equals("customers", StringComparison.OrdinalIgnoreCase))
            return SyncApplyResult.Pending;

        SyncCustomerPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<SyncCustomerPayload>(ev.PayloadJson);
        }
        catch (JsonException)
        {
            return SyncApplyResult.Conflict("Customer synchronization payload is invalid.");
        }

        if (payload is null || payload.SyncId == Guid.Empty || payload.BranchId <= 0)
            return SyncApplyResult.Conflict("Customer synchronization payload is incomplete.");

        bool branchExists = await _db.Branches
            .AsNoTracking()
            .AnyAsync(x => x.Id == payload.BranchId && !x.IsDeleted, cancellationToken);
        if (!branchExists)
            return SyncApplyResult.Conflict("The referenced customer branch does not exist.");

        var customer = await _db.Customers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.SyncId == payload.SyncId, cancellationToken);

        if ((ev.Operation.Equals("Create", StringComparison.OrdinalIgnoreCase) || ev.Operation.Equals("Insert", StringComparison.OrdinalIgnoreCase))
            && customer is null)
        {
            customer = new Customer { SyncId = payload.SyncId };
            _db.Customers.Add(customer);
        }
        else if (customer is null)
        {
            return SyncApplyResult.Conflict("The cloud customer record does not exist.");
        }
        else if (ev.Operation.Equals("Update", StringComparison.OrdinalIgnoreCase)
            && (customer.UpdatedAt ?? customer.CreatedAt) > ev.OccurredAtUtc.AddSeconds(2))
        {
            return SyncApplyResult.Conflict("Cloud customer record was modified more recently than this local update.");
        }

        customer.BranchId = payload.BranchId;
        customer.CustomerCode = payload.CustomerCode?.Trim() ?? string.Empty;
        customer.FirstName = payload.FirstName?.Trim() ?? string.Empty;
        customer.LastName = payload.LastName?.Trim() ?? string.Empty;
        customer.Email = string.IsNullOrWhiteSpace(payload.Email) ? null : payload.Email.Trim();
        customer.ContactNumber = payload.ContactNumber?.Trim() ?? string.Empty;
        customer.Address = string.IsNullOrWhiteSpace(payload.Address) ? null : payload.Address.Trim();
        customer.IsActive = payload.IsActive;

        if (ev.Operation.Equals("SoftDelete", StringComparison.OrdinalIgnoreCase)
            || ev.Operation.Equals("Archive", StringComparison.OrdinalIgnoreCase))
        {
            customer.IsDeleted = true;
            customer.DeletedAt = DateTime.UtcNow;
            customer.DeletedBy = _tenantContext.UserId;
        }
        else if (ev.Operation.Equals("Restore", StringComparison.OrdinalIgnoreCase))
        {
            customer.IsDeleted = false;
            customer.DeletedAt = null;
            customer.DeletedBy = null;
        }

        customer.LastSyncedAt = DateTime.UtcNow;
        customer.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private sealed class SyncCustomerPayload
    {
        public Guid SyncId { get; set; }
        public int BranchId { get; set; }
        public string? CustomerCode { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? ContactNumber { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
    }

    private async Task<SyncApplyResult> TryApplyInquiryConversionEventAsync(
        SyncEventItemDto ev,
        CancellationToken cancellationToken)
    {
        InquiryConversionPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<InquiryConversionPayload>(ev.PayloadJson);
        }
        catch (JsonException)
        {
            return SyncApplyResult.Conflict("Inquiry conversion synchronization payload is invalid.");
        }

        if (payload is null
            || payload.InquirySyncId == Guid.Empty
            || payload.CustomerSyncId == Guid.Empty)
        {
            return SyncApplyResult.Conflict("Inquiry conversion synchronization payload is incomplete.");
        }

        var inquiry = await _db.CustomerInquiries
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.SyncId == payload.InquirySyncId, cancellationToken);
        if (inquiry is null)
            return SyncApplyResult.Conflict("The cloud inquiry does not exist.");

        var customer = await _db.Customers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.SyncId == payload.CustomerSyncId, cancellationToken);
        if (customer is null)
            return SyncApplyResult.Conflict("The cloud customer for this inquiry conversion does not exist.");

        inquiry.CustomerId = customer.Id;
        inquiry.Status = InquiryStatus.Resolved;
        inquiry.UpdatedBy = _tenantContext.UserId;
        inquiry.LastSyncedAt = DateTime.UtcNow;
        return SyncApplyResult.Applied;
    }

    private sealed class InquiryConversionPayload
    {
        public Guid InquirySyncId { get; set; }
        public Guid CustomerSyncId { get; set; }
    }

    private async Task<SyncApplyResult> TryApplyVehicleEventAsync(
        SyncEventItemDto ev,
        CancellationToken cancellationToken)
    {
        VehicleSyncPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<VehicleSyncPayload>(ev.PayloadJson);
        }
        catch (JsonException)
        {
            return SyncApplyResult.Conflict("Vehicle synchronization payload is invalid.");
        }

        if (payload is null || payload.SyncId == Guid.Empty
            || (payload.CustomerSyncId == Guid.Empty && payload.CustomerId <= 0))
            return SyncApplyResult.Conflict("Vehicle synchronization payload is incomplete.");

        var customer = payload.CustomerSyncId != Guid.Empty
            ? await _db.Customers.FirstOrDefaultAsync(
                x => x.SyncId == payload.CustomerSyncId && !x.IsDeleted,
                cancellationToken)
            : await _db.Customers.FirstOrDefaultAsync(
                x => x.Id == payload.CustomerId && !x.IsDeleted,
                cancellationToken);
        if (customer is null)
            return SyncApplyResult.Conflict("The referenced vehicle customer does not exist.");

        var vehicle = await _db.Vehicles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.SyncId == payload.SyncId, cancellationToken);

        if (ev.Operation.Equals("Create", StringComparison.OrdinalIgnoreCase)
            && vehicle is null)
        {
            vehicle = new domain.Entities.Tenant.Vehicles.Vehicle { SyncId = payload.SyncId };
            _db.Vehicles.Add(vehicle);
        }
        else if (vehicle is null)
        {
            return SyncApplyResult.Conflict("The cloud vehicle record does not exist.");
        }

        vehicle.CustomerId = customer.Id;
        vehicle.PlateNumber = payload.PlateNumber?.Trim() ?? string.Empty;
        vehicle.Make = payload.Make?.Trim() ?? string.Empty;
        vehicle.Model = payload.Model?.Trim() ?? string.Empty;
        vehicle.Year = payload.Year;
        vehicle.VehicleType = payload.VehicleType?.Trim() ?? "Sedan";
        vehicle.Color = string.IsNullOrWhiteSpace(payload.Color) ? null : payload.Color.Trim();
        vehicle.Vin = string.IsNullOrWhiteSpace(payload.Vin) ? null : payload.Vin.Trim();
        vehicle.Mileage = payload.Mileage;
        vehicle.IsActive = payload.IsActive;

        if (ev.Operation.Equals("SoftDelete", StringComparison.OrdinalIgnoreCase)
            || ev.Operation.Equals("Archive", StringComparison.OrdinalIgnoreCase))
        {
            vehicle.IsDeleted = true;
            vehicle.DeletedAt = DateTime.UtcNow;
            vehicle.DeletedBy = _tenantContext.UserId;
        }
        else if (ev.Operation.Equals("Restore", StringComparison.OrdinalIgnoreCase))
        {
            vehicle.IsDeleted = false;
            vehicle.DeletedAt = null;
            vehicle.DeletedBy = null;
        }

        vehicle.LastSyncedAt = DateTime.UtcNow;
        vehicle.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private sealed class VehicleSyncPayload
    {
        public Guid SyncId { get; set; }
        public int CustomerId { get; set; }
        public Guid CustomerSyncId { get; set; }
        public string? PlateNumber { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public int Year { get; set; }
        public string? VehicleType { get; set; }
        public string? Color { get; set; }
        public string? Vin { get; set; }
        public int? Mileage { get; set; }
        public bool IsActive { get; set; }
    }

    private async Task<SyncApplyResult> TryApplyRepairJobEventAsync(
        SyncEventItemDto ev,
        CancellationToken cancellationToken)
    {
        RepairJobSyncPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<RepairJobSyncPayload>(ev.PayloadJson);
        }
        catch (JsonException)
        {
            return SyncApplyResult.Conflict("Repair-order synchronization payload is invalid.");
        }

        if (payload is null
            || payload.SyncId == Guid.Empty
            || payload.CustomerSyncId == Guid.Empty
            || payload.VehicleSyncId == Guid.Empty)
        {
            return SyncApplyResult.Conflict("Repair-order synchronization payload is incomplete.");
        }

        var customer = await _db.Customers
            .FirstOrDefaultAsync(x => x.SyncId == payload.CustomerSyncId && !x.IsDeleted, cancellationToken);
        var vehicle = await _db.Vehicles
            .FirstOrDefaultAsync(x => x.SyncId == payload.VehicleSyncId && !x.IsDeleted, cancellationToken);
        if (customer is null || vehicle is null)
            return SyncApplyResult.Conflict("Repair-order customer or vehicle does not exist.");

        if (!Enum.TryParse<RepairJobStatus>(payload.Status, true, out var status))
            return SyncApplyResult.Conflict("Repair-order status is invalid.");

        var job = await _db.RepairJobs
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.SyncId == payload.SyncId, cancellationToken);
        if (ev.Operation.Equals("Create", StringComparison.OrdinalIgnoreCase) && job is null)
        {
            job = new domain.Entities.Tenant.RepairJobs.RepairJob { SyncId = payload.SyncId };
            _db.RepairJobs.Add(job);
        }
        else if (job is null)
        {
            return SyncApplyResult.Conflict("The cloud repair order does not exist.");
        }

        job.BranchId = payload.BranchId;
        job.CustomerId = customer.Id;
        job.VehicleId = vehicle.Id;
        job.JobNumber = payload.JobNumber?.Trim() ?? string.Empty;
        job.ReportedIssue = payload.ReportedIssue?.Trim() ?? string.Empty;
        job.InspectionNotes = string.IsNullOrWhiteSpace(payload.InspectionNotes)
            ? null
            : payload.InspectionNotes.Trim();
        job.Status = status;
        job.EstimatedCost = payload.EstimatedCost;
        job.TotalCost = payload.TotalCost;
        job.StartedAt = payload.StartedAt;
        job.CompletedAt = payload.CompletedAt;
        job.IsDeleted = payload.IsDeleted;
        job.LastSyncedAt = DateTime.UtcNow;
        job.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private sealed class RepairJobSyncPayload
    {
        public Guid SyncId { get; set; }
        public int BranchId { get; set; }
        public Guid CustomerSyncId { get; set; }
        public Guid VehicleSyncId { get; set; }
        public string? JobNumber { get; set; }
        public string? ReportedIssue { get; set; }
        public string? InspectionNotes { get; set; }
        public string? Status { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal TotalCost { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsDeleted { get; set; }
    }

    private sealed record SyncApplyResult(SyncStatus Status, string? Error)
    {
        public static SyncApplyResult Applied => new(SyncStatus.Synced, null);
        public static SyncApplyResult AlreadyApplied => Applied;
        public static SyncApplyResult Pending => new(SyncStatus.Pending, null);
        public static SyncApplyResult Conflict(string message) => new(SyncStatus.Conflict, message);
    }

    public async Task<SyncPullResponseDto> PullAsync(string nodeIdentifier, DateTime? sinceUtc, CancellationToken ct = default)
    {
        string node = string.IsNullOrWhiteSpace(nodeIdentifier) ? "Desktop-Local" : nodeIdentifier.Trim();
        // A node with no saved checkpoint needs a full initial snapshot.
        // Using a fixed floor avoids SQL Server datetime underflow and keeps
        // pre-existing cloud records from being skipped after a clean reset.
        DateTime watermark = sinceUtc ?? new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime now = DateTime.UtcNow;

        int branches = await _db.Branches.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int customers = await _db.Customers.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int vehicles = await _db.Vehicles.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int jobs = await _db.RepairJobs.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int payments = await _db.Payments.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        var customerChanges = await _db.Customers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => (x.UpdatedAt ?? x.CreatedAt) > watermark)
            .Select(x => new CustomerSyncRecordDto
            {
                SyncId = x.SyncId,
                BranchId = x.BranchId,
                CustomerCode = x.CustomerCode,
                FirstName = x.FirstName,
                LastName = x.LastName,
                Email = x.Email,
                ContactNumber = x.ContactNumber,
                Address = x.Address,
                IsActive = x.IsActive,
                IsDeleted = x.IsDeleted,
                UpdatedAt = x.UpdatedAt ?? x.CreatedAt
            })
            .ToListAsync(ct);
        var vehicleChanges = await _db.Vehicles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => (x.UpdatedAt ?? x.CreatedAt) > watermark)
            .Select(x => new VehicleSyncRecordDto
            {
                SyncId = x.SyncId,
                CustomerId = x.CustomerId,
                CustomerSyncId = x.Customer.SyncId,
                PlateNumber = x.PlateNumber,
                Make = x.Make,
                Model = x.Model,
                Year = x.Year,
                VehicleType = x.VehicleType,
                Color = x.Color,
                Vin = x.Vin,
                Mileage = x.Mileage,
                IsActive = x.IsActive,
                IsDeleted = x.IsDeleted,
                UpdatedAt = x.UpdatedAt ?? x.CreatedAt
            })
            .ToListAsync(ct);
        var repairJobChanges = await _db.RepairJobs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => (x.UpdatedAt ?? x.CreatedAt) > watermark)
            .Select(x => new RepairJobSyncRecordDto
            {
                SyncId = x.SyncId,
                BranchId = x.BranchId,
                CustomerSyncId = x.Customer.SyncId,
                VehicleSyncId = x.Vehicle.SyncId,
                JobNumber = x.JobNumber,
                ReportedIssue = x.ReportedIssue,
                InspectionNotes = x.InspectionNotes,
                Status = x.Status.ToString(),
                EstimatedCost = x.EstimatedCost,
                TotalCost = x.TotalCost,
                StartedAt = x.StartedAt,
                CompletedAt = x.CompletedAt,
                UpdatedAt = x.UpdatedAt ?? x.CreatedAt,
                IsDeleted = x.IsDeleted
            })
            .ToListAsync(ct);

        var meta = await _db.SyncMetadata.FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        if (meta == null)
        {
            meta = new SyncMetadata { NodeIdentifier = node, CreatedBy = _tenantContext.UserId };
            _db.SyncMetadata.Add(meta);
        }
        meta.LastPullCheckpointUtc = now;
        meta.LastSyncStatus = "Synced";
        meta.LastError = null;
        meta.UpdatedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);

        return new SyncPullResponseDto
        {
            ServerTimestampUtc = now,
            BranchesUpdated = branches,
            CustomersUpdated = customers,
            VehiclesUpdated = vehicles,
            RepairJobsUpdated = jobs,
            PaymentsUpdated = payments,
            CustomerChanges = customerChanges,
            VehicleChanges = vehicleChanges,
            RepairJobChanges = repairJobChanges
        };
    }

    public async Task<List<SyncConflictDto>> GetConflictsAsync(bool includeResolved, CancellationToken ct = default)
    {
        var q = _db.SyncConflicts.AsNoTracking().AsQueryable();
        if (!includeResolved)
            q = q.Where(c => !c.IsResolved);

        return await q.OrderByDescending(c => c.CreatedAt)
            .Select(c => new SyncConflictDto
            {
                Id = c.Id,
                EventId = c.EventId,
                EntityName = c.EntityName,
                EntitySyncId = c.EntitySyncId,
                LocalPayloadJson = c.LocalPayloadJson,
                CloudPayloadJson = c.CloudPayloadJson,
                ConflictReason = c.ConflictReason,
                IsResolved = c.IsResolved,
                ResolutionStrategy = c.ResolutionStrategy,
                ResolvedAt = c.ResolvedAt,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<SyncConflictDto> ResolveConflictAsync(int conflictId, ResolveSyncConflictRequestDto request, CancellationToken ct = default)
    {
        var conflict = await _db.SyncConflicts.FirstOrDefaultAsync(c => c.Id == conflictId, ct)
            ?? throw new NotFoundException(nameof(SyncConflict), conflictId);

        string strategy = string.IsNullOrWhiteSpace(request.ResolutionStrategy) ? "KeepServer" : request.ResolutionStrategy.Trim();
        if (strategy.Equals("KeepLocal", StringComparison.OrdinalIgnoreCase))
        {
            var replayEv = new SyncEventItemDto
            {
                EventId = Guid.NewGuid(),
                EntityName = conflict.EntityName,
                EntitySyncId = conflict.EntitySyncId,
                Operation = "Update",
                PayloadJson = conflict.LocalPayloadJson,
                OccurredAtUtc = DateTime.UtcNow.AddMinutes(1)
            };
            await TryApplyBusinessEventAsync(replayEv, ct);
        }

        conflict.IsResolved = true;
        conflict.ResolutionStrategy = strategy;
        conflict.ResolvedAt = DateTime.UtcNow;
        conflict.ResolvedByUserId = _tenantContext.UserId;
        conflict.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);

        return new SyncConflictDto
        {
            Id = conflict.Id,
            EventId = conflict.EventId,
            EntityName = conflict.EntityName,
            EntitySyncId = conflict.EntitySyncId,
            LocalPayloadJson = conflict.LocalPayloadJson,
            CloudPayloadJson = conflict.CloudPayloadJson,
            ConflictReason = conflict.ConflictReason,
            IsResolved = conflict.IsResolved,
            ResolutionStrategy = conflict.ResolutionStrategy,
            ResolvedAt = conflict.ResolvedAt,
            CreatedAt = conflict.CreatedAt
        };
    }

    private async Task<int> ResolveCloudBranchIdAsync(int fallbackBranchId, CancellationToken ct)
    {
        if (fallbackBranchId > 0 && await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == fallbackBranchId && !b.IsDeleted, ct))
            return fallbackBranchId;
        return await _db.Branches.AsNoTracking().Where(b => !b.IsDeleted).OrderBy(b => b.Id).Select(b => b.Id).FirstOrDefaultAsync(ct);
    }

    private async Task<SyncApplyResult> TryApplyBranchEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        var entity = await _db.Branches.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new Branch { SyncId = ev.EntitySyncId };
            _db.Branches.Add(entity);
        }
        entity.Name = r.TryGetProperty("Name", out var n) ? n.GetString() ?? "Branch" : entity.Name;
        entity.Code = r.TryGetProperty("Code", out var c) ? c.GetString() ?? ("BR-" + Random.Shared.Next(1000, 9999)) : entity.Code;
        entity.Address = r.TryGetProperty("Address", out var a) ? a.GetString() ?? string.Empty : entity.Address;
        entity.ContactNumber = r.TryGetProperty("ContactNumber", out var p) ? p.GetString() ?? string.Empty : entity.ContactNumber;
        entity.Email = r.TryGetProperty("Email", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : entity.Email;
        entity.IsActive = !r.TryGetProperty("IsActive", out var ia) || ia.GetBoolean();
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyInquiryEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        var entity = await _db.CustomerInquiries.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new CustomerInquiry { SyncId = ev.EntitySyncId };
            _db.CustomerInquiries.Add(entity);
        }
        int bid = r.TryGetProperty("BranchId", out var b) && b.TryGetInt32(out int bv) ? bv : 0;
        entity.BranchId = await ResolveCloudBranchIdAsync(bid, ct);
        if (r.TryGetProperty("CustomerSyncId", out var csidEl) && csidEl.ValueKind == JsonValueKind.String
            && Guid.TryParse(csidEl.GetString(), out Guid csid) && csid != Guid.Empty)
        {
            var cloudCust = await _db.Customers.IgnoreQueryFilters().AsNoTracking()
                .FirstOrDefaultAsync(c => c.SyncId == csid, ct);
            if (cloudCust != null) entity.CustomerId = cloudCust.Id;
        }
        entity.ReferenceNumber = r.TryGetProperty("ReferenceNumber", out var rf) ? rf.GetString() ?? ("INQ-" + Random.Shared.Next(10000, 99999)) : entity.ReferenceNumber;
        entity.ContactName = r.TryGetProperty("ContactName", out var cn) ? cn.GetString() ?? "Walk-In" : entity.ContactName;
        entity.ContactNumber = r.TryGetProperty("ContactNumber", out var cp) ? cp.GetString() ?? string.Empty : entity.ContactNumber;
        entity.ContactEmail = r.TryGetProperty("ContactEmail", out var ce) && ce.ValueKind == JsonValueKind.String ? ce.GetString() : entity.ContactEmail;
        entity.Subject = r.TryGetProperty("Subject", out var sj) ? sj.GetString() ?? string.Empty : entity.Subject;
        entity.Description = r.TryGetProperty("Description", out var ds) ? ds.GetString() ?? string.Empty : entity.Description;
        entity.Status = r.TryGetProperty("Status", out var st) && st.TryGetInt32(out int sv) ? (InquiryStatus)sv : InquiryStatus.New;
        if (r.TryGetProperty("Remarks", out var rm) && rm.ValueKind == JsonValueKind.String)
            entity.Remarks = rm.GetString();
        if (r.TryGetProperty("FollowUpDate", out var fud) && fud.ValueKind == JsonValueKind.String && DateTime.TryParse(fud.GetString(), out var parsedFud))
            entity.FollowUpDate = parsedFud;
        if (r.TryGetProperty("LastFollowedUpAt", out var lfu) && lfu.ValueKind == JsonValueKind.String && DateTime.TryParse(lfu.GetString(), out var parsedLfu))
            entity.LastFollowedUpAt = parsedLfu;
        if (r.TryGetProperty("FollowUpCount", out var fuc) && fuc.TryGetInt32(out int fucVal))
            entity.FollowUpCount = Math.Max(entity.FollowUpCount, fucVal);
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyEquipmentEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        var entity = await _db.Equipment.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new Equipment { SyncId = ev.EntitySyncId };
            _db.Equipment.Add(entity);
        }
        int bid = r.TryGetProperty("BranchId", out var b) && b.TryGetInt32(out int bv) ? bv : 0;
        entity.BranchId = await ResolveCloudBranchIdAsync(bid, ct);
        entity.EquipmentCode = r.TryGetProperty("EquipmentCode", out var ec) ? ec.GetString() ?? ("EQ-" + Random.Shared.Next(10000, 99999)) : entity.EquipmentCode;
        entity.Name = r.TryGetProperty("Name", out var nm) ? nm.GetString() ?? "Tool" : entity.Name;
        entity.Category = r.TryGetProperty("Category", out var cat) ? cat.GetString() ?? "General" : entity.Category;
        entity.Condition = r.TryGetProperty("Condition", out var cond) ? cond.GetString() ?? "Good" : entity.Condition;
        entity.Status = r.TryGetProperty("Status", out var st) && st.TryGetInt32(out int sv) ? (EquipmentStatus)sv : EquipmentStatus.Available;
        entity.TotalQuantity = r.TryGetProperty("TotalQuantity", out var tq) && tq.TryGetInt32(out int tqv) ? tqv : 1;
        entity.AvailableQuantity = r.TryGetProperty("AvailableQuantity", out var aq) && aq.TryGetInt32(out int aqv) ? aqv : entity.TotalQuantity;
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyFeedbackEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        Guid custSyncId = r.TryGetProperty("CustomerSyncId", out var cs) && cs.TryGetGuid(out Guid csg) ? csg : Guid.Empty;
        var cust = await _db.Customers.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.SyncId == custSyncId, ct);
        if (cust is null) return SyncApplyResult.Conflict("Referenced customer does not exist in cloud yet.");

        var entity = await _db.CustomerFeedback.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new CustomerFeedback { SyncId = ev.EntitySyncId };
            _db.CustomerFeedback.Add(entity);
        }
        int bid = r.TryGetProperty("BranchId", out var b) && b.TryGetInt32(out int bv) ? bv : cust.BranchId;
        entity.BranchId = await ResolveCloudBranchIdAsync(bid, ct);
        entity.CustomerId = cust.Id;
        entity.ReferenceNumber = r.TryGetProperty("ReferenceNumber", out var rf) ? rf.GetString() ?? ("FB-" + Random.Shared.Next(10000, 99999)) : entity.ReferenceNumber;
        entity.Category = r.TryGetProperty("Category", out var cat) ? cat.GetString() ?? "Service Quality" : entity.Category;
        entity.IsComplaint = r.TryGetProperty("IsComplaint", out var ic) && ic.GetBoolean();
        entity.Rating = r.TryGetProperty("Rating", out var rt) && rt.TryGetInt32(out int rtv) ? rtv : null;
        entity.Subject = r.TryGetProperty("Subject", out var sj) ? sj.GetString() ?? string.Empty : entity.Subject;
        entity.Comments = r.TryGetProperty("Comments", out var cm) ? cm.GetString() ?? string.Empty : entity.Comments;
        entity.Status = r.TryGetProperty("Status", out var st) && st.TryGetInt32(out int sv) ? (FeedbackStatus)sv : FeedbackStatus.Open;
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyPaymentEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        Guid custSyncId = r.TryGetProperty("CustomerSyncId", out var cs) && cs.TryGetGuid(out Guid csg) ? csg : Guid.Empty;
        Guid jobSyncId = r.TryGetProperty("RepairJobSyncId", out var js) && js.TryGetGuid(out Guid jsg) ? jsg : Guid.Empty;

        var cust = await _db.Customers.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.SyncId == custSyncId, ct);
        var job = await _db.RepairJobs.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(j => j.SyncId == jobSyncId, ct);
        if (cust is null || job is null) return SyncApplyResult.Conflict("Referenced customer or repair job does not exist in cloud yet.");

        var entity = await _db.Payments.FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        bool isNew = entity is null;
        if (isNew)
        {
            entity = new Payment { SyncId = ev.EntitySyncId };
            _db.Payments.Add(entity);
        }
        entity!.BranchId = job.BranchId;
        entity.CustomerId = cust.Id;
        entity.RepairJobId = job.Id;
        entity.ReferenceNumber = r.TryGetProperty("ReferenceNumber", out var rf) ? rf.GetString() ?? ("PAY-" + Random.Shared.Next(10000, 99999)) : entity.ReferenceNumber;
        entity.Amount = r.TryGetProperty("Amount", out var am) && am.TryGetDecimal(out decimal amv) ? amv : entity.Amount;
        entity.PaymentMethod = r.TryGetProperty("PaymentMethod", out var pm) && pm.TryGetInt32(out int pmv) ? (PaymentMethod)pmv : PaymentMethod.Cash;
        entity.Status = r.TryGetProperty("Status", out var st) && st.TryGetInt32(out int sv) ? (PaymentStatus)sv : PaymentStatus.Completed;
        entity.PaidAt = r.TryGetProperty("PaidAt", out var pa) && pa.TryGetDateTime(out DateTime pav) ? pav : DateTime.UtcNow;
        entity.Notes = r.TryGetProperty("Notes", out var nt) && nt.ValueKind == JsonValueKind.String ? nt.GetString() : entity.Notes;
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;

        if (isNew)
        {
            await _db.SaveChangesAsync(ct);
            string rcpNo = r.TryGetProperty("ReceiptNumber", out var rn) ? rn.GetString() ?? ("RCP-" + Random.Shared.Next(10000, 99999)) : ("RCP-" + Random.Shared.Next(10000, 99999));
            _db.Receipts.Add(new Receipt
            {
                PaymentId = entity.Id,
                ReceiptNumber = rcpNo,
                IssuedAt = entity.PaidAt,
                TotalAmount = entity.Amount,
                CreatedBy = _tenantContext.UserId
            });
        }
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyLoyaltyProgramEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        var entity = await _db.LoyaltyPrograms.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new LoyaltyProgram { SyncId = ev.EntitySyncId };
            _db.LoyaltyPrograms.Add(entity);
        }
        entity.Name = r.TryGetProperty("Name", out var nm) ? nm.GetString() ?? "Loyalty Program" : entity.Name;
        entity.Description = r.TryGetProperty("Description", out var ds) && ds.ValueKind == JsonValueKind.String ? ds.GetString() : entity.Description;
        entity.PointsPerCurrencyUnit = r.TryGetProperty("PointsPerCurrencyUnit", out var pp) && pp.TryGetDecimal(out decimal ppv) ? ppv : entity.PointsPerCurrencyUnit;
        entity.CurrencyValuePerPoint = r.TryGetProperty("CurrencyValuePerPoint", out var cv) && cv.TryGetDecimal(out decimal cvv) ? cvv : entity.CurrencyValuePerPoint;
        entity.MinimumRedeemablePoints = r.TryGetProperty("MinimumRedeemablePoints", out var mr) && mr.TryGetInt32(out int mrv) ? mrv : entity.MinimumRedeemablePoints;
        entity.ValidFrom = r.TryGetProperty("ValidFrom", out var vf) && vf.TryGetDateTime(out DateTime vfv) ? vfv : DateTime.UtcNow.Date;
        entity.ValidUntil = r.TryGetProperty("ValidUntil", out var vu) && vu.ValueKind == JsonValueKind.String && DateTime.TryParse(vu.GetString(), out DateTime vuv) ? vuv : null;
        entity.ApprovalStatus = r.TryGetProperty("ApprovalStatus", out var ap) ? ap.GetString() ?? "Approved" : entity.ApprovalStatus;
        entity.IsActive = !r.TryGetProperty("IsActive", out var ia) || ia.GetBoolean();
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }

    private async Task<SyncApplyResult> TryApplyDiscountEventAsync(SyncEventItemDto ev, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(ev.PayloadJson);
        var r = doc.RootElement;
        var entity = await _db.DiscountPromotions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.SyncId == ev.EntitySyncId, ct);
        if (entity is null)
        {
            entity = new DiscountPromotion { SyncId = ev.EntitySyncId };
            _db.DiscountPromotions.Add(entity);
        }
        entity.PromoCode = r.TryGetProperty("PromoCode", out var pc) ? pc.GetString() ?? ("PROMO-" + Random.Shared.Next(1000, 9999)) : entity.PromoCode;
        entity.Name = r.TryGetProperty("Name", out var nm) ? nm.GetString() ?? "Promotion" : entity.Name;
        entity.DiscountType = r.TryGetProperty("DiscountType", out var dt) ? dt.GetString() ?? "Percentage" : entity.DiscountType;
        entity.DiscountValue = r.TryGetProperty("DiscountValue", out var dv) && dv.TryGetDecimal(out decimal dvv) ? dvv : entity.DiscountValue;
        entity.MinimumSpend = r.TryGetProperty("MinimumSpend", out var ms) && ms.TryGetDecimal(out decimal msv) ? msv : null;
        entity.EligibilityCriteria = r.TryGetProperty("EligibilityCriteria", out var ec) ? ec.GetString() ?? "All Customers" : entity.EligibilityCriteria;
        entity.ValidFrom = r.TryGetProperty("ValidFrom", out var vf) && vf.TryGetDateTime(out DateTime vfv) ? vfv : DateTime.UtcNow.Date;
        entity.ValidUntil = r.TryGetProperty("ValidUntil", out var vu) && vu.ValueKind == JsonValueKind.String && DateTime.TryParse(vu.GetString(), out DateTime vuv) ? vuv : null;
        entity.ApprovalStatus = r.TryGetProperty("ApprovalStatus", out var ap) ? ap.GetString() ?? "Approved" : entity.ApprovalStatus;
        entity.IsActive = !r.TryGetProperty("IsActive", out var ia) || ia.GetBoolean();
        entity.IsDeleted = r.TryGetProperty("IsDeleted", out var id) && id.GetBoolean();
        entity.LastSyncedAt = DateTime.UtcNow;
        entity.UpdatedBy = _tenantContext.UserId;
        return SyncApplyResult.Applied;
    }
}
