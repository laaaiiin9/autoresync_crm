#if NET
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.infrastructure.Services.Local;
using AutoResync.Services.Api;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    public static class LocalDatabaseBootstrapper
    {
        public static async Task SyncBranchesAsync(ApiClient apiClient, CancellationToken cancellationToken = default)
        {
            string connectionString = AppSettings.LocalDatabaseConnection;
            if (apiClient == null || string.IsNullOrWhiteSpace(connectionString)) return;
            await SafePullAsync(async () =>
            {
                var branches = await FetchAllPagesAsync<BranchDto>(apiClient, "api/branches", cancellationToken);
                if (branches.Count > 0) await UpsertBranchesAsync(connectionString, branches, cancellationToken);
            });
        }

        public static async Task SyncEmployeesAsync(ApiClient apiClient, CancellationToken cancellationToken = default)
        {
            string connectionString = AppSettings.LocalDatabaseConnection;
            if (apiClient == null || string.IsNullOrWhiteSpace(connectionString)) return;
            await SafePullAsync(async () =>
            {
                var employees = await FetchAllPagesAsync<EmployeeDto>(apiClient, "api/employees", cancellationToken);
                if (employees.Count > 0) await UpsertEmployeesAsync(connectionString, employees, cancellationToken);
            });
        }

        public static async Task<bool> InitializeAsync(
            ApiClient apiClient,
            CancellationToken cancellationToken = default,
            Action<string> onProgress = null)
        {
            string connectionString = AppSettings.LocalDatabaseConnection;
            if (string.IsNullOrWhiteSpace(connectionString)) return false;

            try
            {
                onProgress?.Invoke("Preparing local SQL database...");
                var appliedMigrations = await new LocalDatabaseProvisioningService()
                    .ApplyMigrationsAsync(connectionString, cancellationToken);

                await EnsureSyncOutboxTrackingColumnsAsync(connectionString, cancellationToken);
                await LocalEfOutboxStore.RecoverInterruptedAsync(cancellationToken);

                if (apiClient == null) return true;

                // Pull ALL operational modules from cloud in FK dependency order so
                // every module works 100% offline immediately after first sign-in.
                onProgress?.Invoke("Syncing branches and employees...");
                await SafePullAsync(async () =>
                {
                    var branches = await FetchAllPagesAsync<BranchDto>(apiClient, "api/branches", cancellationToken);
                    if (branches.Count > 0) await UpsertBranchesAsync(connectionString, branches, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var employees = await FetchAllPagesAsync<EmployeeDto>(apiClient, "api/employees", cancellationToken);
                    if (employees.Count > 0) await UpsertEmployeesAsync(connectionString, employees, cancellationToken);
                });

                onProgress?.Invoke("Syncing customers and vehicles...");
                await SafePullAsync(async () =>
                {
                    var customers = await FetchAllPagesAsync<CustomerDto>(apiClient, "api/customers", cancellationToken);
                    if (customers.Count > 0) await UpsertCustomersAsync(connectionString, customers, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var vehicles = await FetchAllPagesAsync<VehicleDto>(apiClient, "api/vehicles", cancellationToken);
                    if (vehicles.Count > 0) await UpsertVehiclesAsync(connectionString, vehicles, cancellationToken);
                });

                onProgress?.Invoke("Syncing repair jobs, inquiries and equipment...");
                await SafePullAsync(async () =>
                {
                    var jobs = await FetchAllPagesAsync<RepairJobDto>(apiClient, "api/repair-jobs", cancellationToken);
                    if (jobs.Count > 0) await UpsertRepairJobsAsync(connectionString, jobs, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var inquiries = await FetchAllPagesAsync<InquiryDto>(apiClient, "api/inquiries", cancellationToken);
                    if (inquiries.Count > 0) await UpsertInquiriesAsync(connectionString, inquiries, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var equipment = await FetchAllPagesAsync<EquipmentDto>(apiClient, "api/equipment", cancellationToken);
                    if (equipment.Count > 0) await UpsertEquipmentAsync(connectionString, equipment, cancellationToken);
                });

                onProgress?.Invoke("Syncing payments, feedback and retention data...");
                await SafePullAsync(async () =>
                {
                    var payments = await FetchAllPagesAsync<PaymentDto>(apiClient, "api/payments", cancellationToken);
                    if (payments.Count > 0) await UpsertPaymentsAsync(connectionString, payments, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var feedback = await FetchAllPagesAsync<FeedbackDto>(apiClient, "api/feedback", cancellationToken);
                    if (feedback.Count > 0) await UpsertFeedbackAsync(connectionString, feedback, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var programs = await FetchAllPagesAsync<LoyaltyProgramDto>(apiClient, "api/loyalty/programs", cancellationToken);
                    if (programs.Count > 0) await UpsertLoyaltyProgramsAsync(connectionString, programs, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var discounts = await FetchAllPagesAsync<DiscountPromotionDto>(apiClient, "api/retention/discounts", cancellationToken);
                    if (discounts.Count > 0) await UpsertDiscountsAsync(connectionString, discounts, cancellationToken);
                });

                await SafePullAsync(async () =>
                {
                    var logs = await FetchAllPagesAsync<TenantAuditLogItemDto>(apiClient, "api/audit-logs", cancellationToken, maxPages: 3);
                    if (logs.Count > 0) await UpsertAuditLogsAsync(connectionString, logs, cancellationToken);
                });

                if (!string.IsNullOrWhiteSpace(AppSettings.InstallationId))
                {
                    await SafePullAsync(async () =>
                    {
                        string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0";
                        await apiClient.PostJsonAsync<object, object>(
                            "api/installations/heartbeat",
                            new
                            {
                                InstallationId = AppSettings.InstallationId,
                                AgentVersion = version,
                                LocalSchemaVersion = appliedMigrations.LastOrDefault()
                            },
                            cancellationToken);
                    });
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static async Task SafePullAsync(Func<Task> action)
        {
            try { await action(); } catch { }
        }

        private static async Task<List<TDto>> FetchAllPagesAsync<TDto>(
            ApiClient apiClient,
            string route,
            CancellationToken ct,
            int maxPages = 10)
        {
            var all = new List<TDto>();
            for (int page = 1; page <= maxPages; page++)
            {
                string sep = route.Contains("?") ? "&" : "?";
                var res = await apiClient.GetJsonAsync<PagedResultDto<TDto>>(
                    route + sep + "pageNumber=" + page + "&pageSize=100&includeArchived=true", ct);
                if (res?.Items == null || res.Items.Count == 0) break;
                all.AddRange(res.Items);
                if (all.Count >= res.TotalCount || res.Items.Count < 100) break;
            }
            return all;
        }

        private static LocalDbContext CreateDb(string connectionString)
        {
            var options = new DbContextOptionsBuilder<LocalDbContext>()
                .UseSqlServer(connectionString, sql =>
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Local"))
                .Options;
            return new LocalDbContext(options);
        }

        private static async Task UpsertBranchesAsync(string connectionString, IReadOnlyList<BranchDto> branches, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Branches ON;", ct);
            foreach (var b in branches)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @Id)
    UPDATE dbo.Branches SET Name=@Name, Code=@Code, Address=@Address, ContactNumber=@ContactNumber, Email=@Email, IsActive=@IsActive, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id;
ELSE
    INSERT INTO dbo.Branches (Id, Name, Code, Address, ContactNumber, Email, IsActive, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Id, @Name, @Code, @Address, @ContactNumber, @Email, @IsActive, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Id", b.Id);
                AddParameter(cmd, "@Name", b.Name ?? string.Empty);
                AddParameter(cmd, "@Code", b.Code ?? ("BR-" + b.Id));
                AddParameter(cmd, "@Address", b.Address ?? string.Empty);
                AddParameter(cmd, "@ContactNumber", b.ContactNumber ?? string.Empty);
                AddParameter(cmd, "@Email", (object)b.Email ?? DBNull.Value);
                AddParameter(cmd, "@IsActive", b.IsActive);
                AddParameter(cmd, "@IsDeleted", b.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Branches OFF;", ct);
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertEmployeesAsync(string connectionString, IReadOnlyList<EmployeeDto> employees, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Employees ON;", ct);
            foreach (var emp in employees)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Employees WHERE Id = @Id)
    UPDATE dbo.Employees SET BranchId=@BranchId, EmployeeCode=@EmployeeCode, FirstName=@FirstName, LastName=@LastName, Email=@Email, ContactNumber=@ContactNumber, Position=@Position, Specialization=@Specialization, IsActive=@IsActive, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId)
    INSERT INTO dbo.Employees (Id, BranchId, EmployeeCode, FirstName, LastName, Email, ContactNumber, Position, Specialization, HireDate, IsActive, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Id, @BranchId, @EmployeeCode, @FirstName, @LastName, @Email, @ContactNumber, @Position, @Specialization, SYSUTCDATETIME(), @IsActive, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Id", emp.Id);
                AddParameter(cmd, "@BranchId", emp.BranchId);
                AddParameter(cmd, "@EmployeeCode", emp.EmployeeCode ?? ("EMP-" + emp.Id));
                AddParameter(cmd, "@FirstName", emp.FirstName ?? string.Empty);
                AddParameter(cmd, "@LastName", emp.LastName ?? string.Empty);
                AddParameter(cmd, "@Email", emp.Email ?? string.Empty);
                AddParameter(cmd, "@ContactNumber", emp.ContactNumber ?? string.Empty);
                AddParameter(cmd, "@Position", emp.Position ?? emp.RoleName ?? "Staff");
                AddParameter(cmd, "@Specialization", (object)emp.Specialization ?? DBNull.Value);
                AddParameter(cmd, "@IsActive", emp.IsActive);
                AddParameter(cmd, "@IsDeleted", emp.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Employees OFF;", ct);
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertCustomersAsync(string connectionString, IReadOnlyList<CustomerDto> customers, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Customers ON;", ct);
            foreach (var c in customers)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @Id OR CustomerCode = @Code)
    UPDATE dbo.Customers SET BranchId=@BranchId, FirstName=@FirstName, LastName=@LastName, Email=@Email, ContactNumber=@ContactNumber, Address=@Address, IsActive=@IsActive, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id OR CustomerCode=@Code;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId)
    INSERT INTO dbo.Customers (Id, BranchId, CustomerCode, FirstName, LastName, Email, ContactNumber, Address, IsActive, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Id, @BranchId, @Code, @FirstName, @LastName, @Email, @ContactNumber, @Address, @IsActive, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Id", c.Id);
                AddParameter(cmd, "@BranchId", c.BranchId);
                AddParameter(cmd, "@Code", c.CustomerCode ?? ("CUST-" + c.Id));
                AddParameter(cmd, "@FirstName", c.FirstName ?? string.Empty);
                AddParameter(cmd, "@LastName", c.LastName ?? string.Empty);
                AddParameter(cmd, "@Email", (object)c.Email ?? DBNull.Value);
                AddParameter(cmd, "@ContactNumber", c.ContactNumber ?? string.Empty);
                AddParameter(cmd, "@Address", (object)c.Address ?? DBNull.Value);
                AddParameter(cmd, "@IsActive", c.IsActive);
                AddParameter(cmd, "@IsDeleted", c.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Customers OFF;", ct);
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertVehiclesAsync(string connectionString, IReadOnlyList<VehicleDto> vehicles, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Vehicles ON;", ct);
            foreach (var v in vehicles)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Vehicles WHERE Id = @Id OR PlateNumber = @Plate)
    UPDATE dbo.Vehicles SET CustomerId=@CustomerId, Make=@Make, Model=@Model, Year=@Year, VehicleType=@VehicleType, Color=@Color, IsActive=@IsActive, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id OR PlateNumber=@Plate;
ELSE IF EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @CustomerId)
    INSERT INTO dbo.Vehicles (Id, CustomerId, PlateNumber, Make, Model, Year, VehicleType, Color, Mileage, IsActive, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Id, @CustomerId, @Plate, @Make, @Model, @Year, @VehicleType, @Color, 0, @IsActive, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Id", v.Id);
                AddParameter(cmd, "@CustomerId", v.CustomerId);
                AddParameter(cmd, "@Plate", v.PlateNumber ?? ("PLT-" + v.Id));
                AddParameter(cmd, "@Make", v.Make ?? string.Empty);
                AddParameter(cmd, "@Model", v.Model ?? string.Empty);
                AddParameter(cmd, "@Year", v.Year > 0 ? v.Year : DateTime.UtcNow.Year);
                AddParameter(cmd, "@VehicleType", v.VehicleType ?? "Sedan");
                AddParameter(cmd, "@Color", (object)v.Color ?? DBNull.Value);
                AddParameter(cmd, "@IsActive", v.IsActive);
                AddParameter(cmd, "@IsDeleted", v.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.Vehicles OFF;", ct);
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertRepairJobsAsync(string connectionString, IReadOnlyList<RepairJobDto> jobs, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.RepairJobs ON;", ct);
            foreach (var j in jobs)
            {
                int statusInt = (int)RepairJobStatus.Pending;
                if (Enum.TryParse<RepairJobStatus>(j.Status, true, out var parsed)) statusInt = (int)parsed;
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.RepairJobs WHERE Id = @Id OR JobNumber = @JobNo)
    UPDATE dbo.RepairJobs SET ReportedIssue=@Issue, InspectionNotes=@Notes, Status=@Status, EstimatedCost=@Est, TotalCost=@Total, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Id=@Id OR JobNumber=@JobNo;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId) AND EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @CustomerId) AND EXISTS (SELECT 1 FROM dbo.Vehicles WHERE Id = @VehicleId)
    INSERT INTO dbo.RepairJobs (Id, BranchId, CustomerId, VehicleId, JobNumber, ReportedIssue, InspectionNotes, Status, EstimatedCost, TotalCost, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Id, @BranchId, @CustomerId, @VehicleId, @JobNo, @Issue, @Notes, @Status, @Est, @Total, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Id", j.Id);
                AddParameter(cmd, "@BranchId", j.BranchId);
                AddParameter(cmd, "@CustomerId", j.CustomerId);
                AddParameter(cmd, "@VehicleId", j.VehicleId);
                AddParameter(cmd, "@JobNo", j.JobNumber ?? ("RJ-" + j.Id));
                AddParameter(cmd, "@Issue", j.ReportedIssue ?? string.Empty);
                AddParameter(cmd, "@Notes", (object)j.InspectionNotes ?? DBNull.Value);
                AddParameter(cmd, "@Status", statusInt);
                AddParameter(cmd, "@Est", j.EstimatedCost);
                AddParameter(cmd, "@Total", j.TotalCost);
                AddParameter(cmd, "@IsDeleted", j.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await ExecuteAsync(conn, tx, "SET IDENTITY_INSERT dbo.RepairJobs OFF;", ct);

            // Sync current mechanic assignments for pulled repair jobs so Assigned Mechanic
            // and Mechanic-only job filtering work accurately from Local SQL.
            foreach (var j in jobs)
            {
                if (string.IsNullOrWhiteSpace(j.AssignedMechanicName)
                    || string.Equals(j.AssignedMechanicName, "Unassigned", StringComparison.OrdinalIgnoreCase))
                    continue;

                await using var acmd = conn.CreateCommand();
                acmd.Transaction = tx;
                acmd.CommandText = @"
DECLARE @JobId INT = (SELECT TOP 1 Id FROM dbo.RepairJobs WHERE Id = @Id OR JobNumber = @JobNo);
DECLARE @EmpId INT = (SELECT TOP 1 Id FROM dbo.Employees WHERE LTRIM(RTRIM(FirstName + ' ' + LastName)) = @MechName AND IsDeleted = 0);
IF @JobId IS NOT NULL AND @EmpId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.RepairJobAssignments WHERE RepairJobId = @JobId AND MechanicEmployeeId = @EmpId AND IsCurrent = 1)
    BEGIN
        UPDATE dbo.RepairJobAssignments SET IsCurrent = 0 WHERE RepairJobId = @JobId AND IsCurrent = 1;
        INSERT INTO dbo.RepairJobAssignments (RepairJobId, MechanicEmployeeId, AssignedAt, IsCurrent, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
        VALUES (@JobId, @EmpId, SYSUTCDATETIME(), 1, SYSUTCDATETIME(), 0, NEWID(), SYSUTCDATETIME());
    END
END";
                AddParameter(acmd, "@Id", j.Id);
                AddParameter(acmd, "@JobNo", j.JobNumber ?? ("RJ-" + j.Id));
                AddParameter(acmd, "@MechName", j.AssignedMechanicName.Trim());
                await acmd.ExecuteNonQueryAsync(ct);
            }

            // Sync added services for pulled repair jobs so offline viewing shows all services.
            foreach (var j in jobs)
            {
                if (j.Services == null || j.Services.Count == 0)
                    continue;

                foreach (var s in j.Services)
                {
                    await using var scmd = conn.CreateCommand();
                    scmd.Transaction = tx;
                    scmd.CommandText = @"
DECLARE @JobId INT = (SELECT TOP 1 Id FROM dbo.RepairJobs WHERE Id = @JobIdParam OR JobNumber = @JobNo);
IF @JobId IS NOT NULL
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM dbo.RepairJobServices
        WHERE RepairJobId = @JobId
          AND ServiceName = @ServiceName
          AND ServiceCategory = @ServiceCategory
          AND Quantity = @Quantity
          AND UnitPrice = @UnitPrice
          AND IsDeleted = 0)
    BEGIN
        INSERT INTO dbo.RepairJobServices (RepairJobId, ServiceCategory, ServiceName, Quantity, UnitPrice, LineTotal, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
        VALUES (@JobId, @ServiceCategory, @ServiceName, @Quantity, @UnitPrice, @LineTotal, @CreatedAt, 0, NEWID(), SYSUTCDATETIME());
    END
END";
                    AddParameter(scmd, "@JobIdParam", j.Id);
                    AddParameter(scmd, "@JobNo", j.JobNumber ?? ("RJ-" + j.Id));
                    AddParameter(scmd, "@ServiceCategory", s.ServiceCategory ?? "General");
                    AddParameter(scmd, "@ServiceName", s.ServiceName ?? string.Empty);
                    AddParameter(scmd, "@Quantity", s.Quantity > 0 ? s.Quantity : 1);
                    AddParameter(scmd, "@UnitPrice", s.UnitPrice);
                    AddParameter(scmd, "@LineTotal", s.LineTotal);
                    AddParameter(scmd, "@CreatedAt", s.CreatedAt == default ? DateTime.UtcNow : s.CreatedAt);
                    await scmd.ExecuteNonQueryAsync(ct);
                }
            }

            await tx.CommitAsync(ct);
        }

        private static async Task UpsertInquiriesAsync(string connectionString, IReadOnlyList<InquiryDto> inquiries, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var inq in inquiries)
            {
                int statusInt = (int)InquiryStatus.New;
                if (Enum.TryParse<InquiryStatus>(inq.Status, true, out var parsed)) statusInt = (int)parsed;
                Guid syncId = inq.SyncId != Guid.Empty ? inq.SyncId : Guid.NewGuid();
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.CustomerInquiries WHERE ReferenceNumber = @RefNo OR SyncId = @SyncId)
    UPDATE dbo.CustomerInquiries SET ContactName=@ContactName, ContactNumber=@ContactNumber, ContactEmail=@ContactEmail, Subject=@Subject, Description=@Description, Status=@Status, Remarks=@Remarks, FollowUpDate=@FollowUpDate, LastFollowedUpAt=@LastFollowedUpAt, FollowUpCount=@FollowUpCount, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE ReferenceNumber=@RefNo OR SyncId=@SyncId;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId)
    INSERT INTO dbo.CustomerInquiries (BranchId, ReferenceNumber, ContactName, ContactNumber, ContactEmail, Subject, Description, Status, Remarks, FollowUpDate, LastFollowedUpAt, FollowUpCount, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@BranchId, @RefNo, @ContactName, @ContactNumber, @ContactEmail, @Subject, @Description, @Status, @Remarks, @FollowUpDate, @LastFollowedUpAt, @FollowUpCount, SYSUTCDATETIME(), @IsDeleted, @SyncId, SYSUTCDATETIME());";
                AddParameter(cmd, "@BranchId", inq.BranchId);
                AddParameter(cmd, "@RefNo", inq.ReferenceNumber ?? ("INQ-" + inq.Id));
                AddParameter(cmd, "@ContactName", inq.ContactName ?? string.Empty);
                AddParameter(cmd, "@ContactNumber", inq.ContactNumber ?? string.Empty);
                AddParameter(cmd, "@ContactEmail", (object)inq.ContactEmail ?? DBNull.Value);
                AddParameter(cmd, "@Subject", inq.Subject ?? string.Empty);
                AddParameter(cmd, "@Description", inq.Description ?? string.Empty);
                AddParameter(cmd, "@Status", statusInt);
                AddParameter(cmd, "@Remarks", (object)inq.Remarks ?? DBNull.Value);
                AddParameter(cmd, "@FollowUpDate", (object)inq.FollowUpDate ?? DBNull.Value);
                AddParameter(cmd, "@LastFollowedUpAt", (object)inq.LastFollowedUpAt ?? DBNull.Value);
                AddParameter(cmd, "@FollowUpCount", inq.FollowUpCount);
                AddParameter(cmd, "@IsDeleted", inq.IsDeleted);
                AddParameter(cmd, "@SyncId", syncId);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertEquipmentAsync(string connectionString, IReadOnlyList<EquipmentDto> items, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var eq in items)
            {
                int statusInt = (int)EquipmentStatus.Available;
                if (Enum.TryParse<EquipmentStatus>(eq.Status, true, out var parsed)) statusInt = (int)parsed;
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.Equipment WHERE EquipmentCode = @Code)
    UPDATE dbo.Equipment SET Name=@Name, Category=@Category, Condition=@Condition, Status=@Status, TotalQuantity=@TotalQty, AvailableQuantity=@AvailQty, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE EquipmentCode=@Code;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId)
    INSERT INTO dbo.Equipment (BranchId, EquipmentCode, Name, Category, Condition, Status, TotalQuantity, AvailableQuantity, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@BranchId, @Code, @Name, @Category, @Condition, @Status, @TotalQty, @AvailQty, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@BranchId", eq.BranchId);
                AddParameter(cmd, "@Code", eq.EquipmentCode ?? ("EQ-" + eq.Id));
                AddParameter(cmd, "@Name", eq.Name ?? string.Empty);
                AddParameter(cmd, "@Category", eq.Category ?? "General");
                AddParameter(cmd, "@Condition", eq.Condition ?? "Good");
                AddParameter(cmd, "@Status", statusInt);
                AddParameter(cmd, "@TotalQty", eq.TotalQuantity);
                AddParameter(cmd, "@AvailQty", eq.AvailableQuantity);
                AddParameter(cmd, "@IsDeleted", eq.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertPaymentsAsync(string connectionString, IReadOnlyList<PaymentDto> payments, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var p in payments)
            {
                int methodInt = (int)PaymentMethod.Cash;
                if (Enum.TryParse<PaymentMethod>(p.PaymentMethod, true, out var pm)) methodInt = (int)pm;
                int statusInt = (int)PaymentStatus.Completed;
                if (Enum.TryParse<PaymentStatus>(p.Status, true, out var ps)) statusInt = (int)ps;

                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE ReferenceNumber = @RefNo)
BEGIN
    DECLARE @JobId INT, @CustId INT, @BrId INT;
    SELECT TOP 1 @JobId = Id, @CustId = CustomerId, @BrId = BranchId FROM dbo.RepairJobs WHERE JobNumber = @JobNo;
    IF @JobId IS NOT NULL
    BEGIN
        INSERT INTO dbo.Payments (BranchId, CustomerId, RepairJobId, ReferenceNumber, Amount, PaymentMethod, Status, PaidAt, CreatedAt, SyncId, LastSyncedAt)
        VALUES (@BrId, @CustId, @JobId, @RefNo, @Amount, @Method, @Status, @PaidAt, @PaidAt, NEWID(), SYSUTCDATETIME());
        DECLARE @NewPayId INT = SCOPE_IDENTITY();
        IF @RcpNo IS NOT NULL AND @RcpNo <> '' AND NOT EXISTS (SELECT 1 FROM dbo.Receipts WHERE ReceiptNumber = @RcpNo)
            INSERT INTO dbo.Receipts (PaymentId, ReceiptNumber, IssuedAt, TotalAmount, IsVoided, CreatedAt, SyncId, LastSyncedAt)
            VALUES (@NewPayId, @RcpNo, @PaidAt, @Amount, CASE WHEN @Status IN (1, 4) THEN 0 ELSE 1 END, @PaidAt, NEWID(), SYSUTCDATETIME());
    END
END";
                AddParameter(cmd, "@RefNo", p.ReferenceNumber ?? ("PAY-" + p.Id));
                AddParameter(cmd, "@JobNo", p.JobNumber ?? string.Empty);
                AddParameter(cmd, "@RcpNo", (object)p.ReceiptNumber ?? DBNull.Value);
                AddParameter(cmd, "@Amount", p.Amount);
                AddParameter(cmd, "@Method", methodInt);
                AddParameter(cmd, "@Status", statusInt);
                AddParameter(cmd, "@PaidAt", p.PaidAt == default ? DateTime.UtcNow : p.PaidAt);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertFeedbackAsync(string connectionString, IReadOnlyList<FeedbackDto> items, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var f in items)
            {
                int statusInt = (int)FeedbackStatus.Open;
                if (Enum.TryParse<FeedbackStatus>(f.Status, true, out var fs)) statusInt = (int)fs;
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.CustomerFeedback WHERE ReferenceNumber = @RefNo)
    UPDATE dbo.CustomerFeedback SET Category=@Cat, IsComplaint=@IsCmp, Rating=@Rating, Subject=@Subj, Comments=@Comm, Status=@Status, ResolutionNotes=@Res, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE ReferenceNumber=@RefNo;
ELSE IF EXISTS (SELECT 1 FROM dbo.Branches WHERE Id = @BranchId) AND EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @CustomerId)
    INSERT INTO dbo.CustomerFeedback (BranchId, CustomerId, ReferenceNumber, Category, IsComplaint, Rating, Subject, Comments, Status, ResolutionNotes, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@BranchId, @CustomerId, @RefNo, @Cat, @IsCmp, @Rating, @Subj, @Comm, @Status, @Res, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@BranchId", f.BranchId);
                AddParameter(cmd, "@CustomerId", f.CustomerId);
                AddParameter(cmd, "@RefNo", f.ReferenceNumber ?? ("FB-" + f.Id));
                AddParameter(cmd, "@Cat", f.Category ?? "Service Quality");
                AddParameter(cmd, "@IsCmp", f.IsComplaint);
                AddParameter(cmd, "@Rating", (object)f.Rating ?? DBNull.Value);
                AddParameter(cmd, "@Subj", f.Subject ?? string.Empty);
                AddParameter(cmd, "@Comm", f.Comments ?? string.Empty);
                AddParameter(cmd, "@Status", statusInt);
                AddParameter(cmd, "@Res", (object)f.ResolutionNotes ?? DBNull.Value);
                AddParameter(cmd, "@IsDeleted", f.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertLoyaltyProgramsAsync(string connectionString, IReadOnlyList<LoyaltyProgramDto> items, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var p in items)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.LoyaltyPrograms WHERE Name = @Name)
    UPDATE dbo.LoyaltyPrograms SET Description=@Desc, PointsPerCurrencyUnit=@Ppu, CurrencyValuePerPoint=@Cvp, MinimumRedeemablePoints=@MinPts, ValidFrom=@VFrom, ValidUntil=@VUntil, ApprovalStatus=@Appr, IsActive=@IsActive, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE Name=@Name;
ELSE
    INSERT INTO dbo.LoyaltyPrograms (Name, Description, PointsPerCurrencyUnit, CurrencyValuePerPoint, MinimumRedeemablePoints, ValidFrom, ValidUntil, ApprovalStatus, IsActive, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Name, @Desc, @Ppu, @Cvp, @MinPts, @VFrom, @VUntil, @Appr, @IsActive, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Name", p.Name ?? ("Program-" + p.Id));
                AddParameter(cmd, "@Desc", (object)p.Description ?? DBNull.Value);
                AddParameter(cmd, "@Ppu", p.PointsPerCurrencyUnit);
                AddParameter(cmd, "@Cvp", p.CurrencyValuePerPoint);
                AddParameter(cmd, "@MinPts", p.MinimumRedeemablePoints);
                AddParameter(cmd, "@VFrom", p.ValidFrom == default ? DateTime.UtcNow.Date : p.ValidFrom);
                AddParameter(cmd, "@VUntil", (object)p.ValidUntil ?? DBNull.Value);
                AddParameter(cmd, "@Appr", string.IsNullOrWhiteSpace(p.ApprovalStatus) ? "Approved" : p.ApprovalStatus);
                AddParameter(cmd, "@IsActive", p.IsActive);
                AddParameter(cmd, "@IsDeleted", p.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertDiscountsAsync(string connectionString, IReadOnlyList<DiscountPromotionDto> items, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var d in items)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF EXISTS (SELECT 1 FROM dbo.DiscountPromotions WHERE PromoCode = @Code)
    UPDATE dbo.DiscountPromotions SET Name=@Name, DiscountType=@DType, DiscountValue=@DVal, MinimumSpend=@MinSpend, EligibilityCriteria=@Elig, ValidFrom=@VFrom, ValidUntil=@VUntil, ApprovalStatus=@Appr, IsActive=@IsActive, TimesApplied=@Used, IsDeleted=@IsDeleted, LastSyncedAt=SYSUTCDATETIME(), UpdatedAt=SYSUTCDATETIME() WHERE PromoCode=@Code;
ELSE
    INSERT INTO dbo.DiscountPromotions (PromoCode, Name, DiscountType, DiscountValue, MinimumSpend, EligibilityCriteria, ValidFrom, ValidUntil, ApprovalStatus, IsActive, TimesApplied, CreatedAt, IsDeleted, SyncId, LastSyncedAt)
    VALUES (@Code, @Name, @DType, @DVal, @MinSpend, @Elig, @VFrom, @VUntil, @Appr, @IsActive, @Used, SYSUTCDATETIME(), @IsDeleted, NEWID(), SYSUTCDATETIME());";
                AddParameter(cmd, "@Code", d.PromoCode ?? ("PROMO-" + d.Id));
                AddParameter(cmd, "@Name", d.Name ?? "Promotion");
                AddParameter(cmd, "@DType", string.IsNullOrWhiteSpace(d.DiscountType) ? "Percentage" : d.DiscountType);
                AddParameter(cmd, "@DVal", d.DiscountValue);
                AddParameter(cmd, "@MinSpend", (object)d.MinimumSpend ?? DBNull.Value);
                AddParameter(cmd, "@Elig", d.EligibilityCriteria ?? "All Customers");
                AddParameter(cmd, "@VFrom", d.ValidFrom == default ? DateTime.UtcNow.Date : d.ValidFrom);
                AddParameter(cmd, "@VUntil", (object)d.ValidUntil ?? DBNull.Value);
                AddParameter(cmd, "@Appr", string.IsNullOrWhiteSpace(d.ApprovalStatus) ? "Approved" : d.ApprovalStatus);
                AddParameter(cmd, "@IsActive", d.IsActive);
                AddParameter(cmd, "@Used", d.TimesApplied);
                AddParameter(cmd, "@IsDeleted", d.IsDeleted);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task UpsertAuditLogsAsync(string connectionString, IReadOnlyList<TenantAuditLogItemDto> logs, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await using var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            foreach (var l in logs)
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM dbo.TenantAuditLogs WHERE Action=@Action AND EntityName=@Entity AND OccurredAt=@OccurredAt)
    INSERT INTO dbo.TenantAuditLogs (BranchId, ActorEmail, Action, EntityName, EntityId, Details, OccurredAt, CreatedAt)
    VALUES (@BranchId, @ActorEmail, @Action, @Entity, @EntityId, @Details, @OccurredAt, @OccurredAt);";
                AddParameter(cmd, "@BranchId", (object)l.BranchId ?? DBNull.Value);
                AddParameter(cmd, "@ActorEmail", (object)l.ActorEmail ?? DBNull.Value);
                AddParameter(cmd, "@Action", l.Action ?? string.Empty);
                AddParameter(cmd, "@Entity", l.EntityName ?? string.Empty);
                AddParameter(cmd, "@EntityId", (object)l.EntityId ?? DBNull.Value);
                AddParameter(cmd, "@Details", (object)l.Details ?? DBNull.Value);
                AddParameter(cmd, "@OccurredAt", l.OccurredAt == default ? DateTime.UtcNow : l.OccurredAt);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }

        private static async Task EnsureSyncOutboxTrackingColumnsAsync(string connectionString, CancellationToken ct)
        {
            await using var db = CreateDb(connectionString);
            await db.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH('dbo.SyncOutbox', 'TenantId') IS NULL
    ALTER TABLE dbo.SyncOutbox ADD TenantId INT NULL;
IF COL_LENGTH('dbo.SyncOutbox', 'LastAttemptAt') IS NULL
    ALTER TABLE dbo.SyncOutbox ADD LastAttemptAt DATETIME2 NULL;", ct);
        }

        private static async Task ExecuteAsync(DbConnection connection, DbTransaction transaction, string sql, CancellationToken ct)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync(ct);
        }

        private static void AddParameter(DbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
    }
}
#endif
