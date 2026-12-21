#if NET
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Controls.Modals;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.Equipment;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Entities.Tenant.Retention;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Local.Context;
using AutoResync.Services.Session;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.Services.Local
{
    /// <summary>
    /// Centralized local-first repository for all tenant operational CRUD modules.
    /// Reads directly from Local SQL Server (LocalDbContext) and commits every write
    /// together with its SyncOutbox entry inside a single local SQL transaction.
    /// </summary>
    public static class LocalTenantModuleService
    {
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public static bool SupportsRoute(string baseRoute)
        {
            string r = NormalizeRoute(baseRoute);
            return r == "api/branches"
                || r == "api/employees"
                || r == "api/inquiries"
                || r == "api/equipment"
                || r == "api/payments"
                || r == "api/feedback"
                || r == "api/loyalty/programs"
                || r == "api/retention/discounts"
                || r == "api/audit-logs";
        }

        private static string NormalizeRoute(string route)
            => (route ?? string.Empty).Trim().Trim('/').ToLowerInvariant();

        public static async Task<PagedResultDto<TDto>> TryGetPagedAsync<TDto>(
            string baseRoute,
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived,
            Dictionary<string, string> extraParams,
            CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return null;
            string route = NormalizeRoute(baseRoute);
            if (!SupportsRoute(route)) return null;

            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return null;

                int page = Math.Max(1, pageNumber);
                int size = Math.Clamp(pageSize, 1, 100);
                string term = (search ?? string.Empty).Trim().ToLowerInvariant();

                object result = route switch
                {
                    "api/branches" => await GetBranchesAsync(db, page, size, term, includeArchived, ct),
                    "api/employees" => await GetEmployeesAsync(db, page, size, term, includeArchived, extraParams, ct),
                    "api/inquiries" => await GetInquiriesAsync(db, page, size, term, includeArchived, extraParams, ct),
                    "api/equipment" => await GetEquipmentAsync(db, page, size, term, includeArchived, extraParams, ct),
                    "api/payments" => await GetPaymentsAsync(db, page, size, term, extraParams, ct),
                    "api/feedback" => await GetFeedbackAsync(db, page, size, term, includeArchived, extraParams, ct),
                    "api/loyalty/programs" => await GetLoyaltyProgramsAsync(db, page, size, term, includeArchived, ct),
                    "api/retention/discounts" => await GetDiscountsAsync(db, page, size, term, includeArchived, ct),
                    "api/audit-logs" => await GetAuditLogsAsync(db, page, size, term, ct),
                    _ => null
                };

                return result as PagedResultDto<TDto>;
            }
            catch
            {
                return null;
            }
        }

        public static async Task<(bool Handled, TDto Result)> TryCreateAsync<TDto>(
            string baseRoute,
            object payload,
            CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return (false, default);
            string route = NormalizeRoute(baseRoute);
            if (!SupportsRoute(route) || route == "api/audit-logs") return (false, default);

            string json = JsonSerializer.Serialize(payload, JsonOpts);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            object createdDto = null;

            bool ok = await LocalUnitOfWork.ExecuteWithOutboxAsync(async db =>
            {
                switch (route)
                {
                    case "api/branches":
                    {
                        string code = GetString(root, "Code");
                        if (string.IsNullOrWhiteSpace(code))
                            code = "BR-" + DateTime.UtcNow.ToString("yyMMdd") + "-" + Random.Shared.Next(100, 999);
                        var entity = new Branch
                        {
                            Name = GetString(root, "Name") ?? "Branch",
                            Code = code.ToUpperInvariant(),
                            Address = GetString(root, "Address") ?? string.Empty,
                            ContactNumber = GetString(root, "ContactNumber") ?? string.Empty,
                            Email = GetString(root, "Email"),
                            IsActive = GetBool(root, "IsActive", true),
                            CreatedBy = UserSession.UserId
                        };
                        db.Branches.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "branches", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.Name, entity.Code, entity.Address,
                            entity.ContactNumber, entity.Email, entity.IsActive, entity.IsDeleted
                        });
                        createdDto = new BranchDto
                        {
                            Id = entity.Id, Name = entity.Name, Code = entity.Code,
                            Address = entity.Address, ContactNumber = entity.ContactNumber,
                            Email = entity.Email, IsActive = entity.IsActive, CreatedAt = entity.CreatedAt
                        };
                        return true;
                    }
                    case "api/inquiries":
                    {
                        int branchId = GetInt(root, "BranchId", await DefaultBranchIdAsync(db, ct));
                        int? customerId = GetNullableInt(root, "CustomerId");
                        string contactName = GetString(root, "ContactName");
                        string contactNumber = GetString(root, "ContactNumber");
                        string contactEmail = GetString(root, "ContactEmail");
                        Guid? customerSyncId = null;

                        if (customerId.HasValue)
                        {
                            var cust = await db.Customers.IgnoreQueryFilters().AsNoTracking()
                                .FirstOrDefaultAsync(c => c.Id == customerId.Value, ct);
                            if (cust != null)
                            {
                                customerSyncId = cust.SyncId;
                                if (string.IsNullOrWhiteSpace(contactName))
                                    contactName = (cust.FirstName + " " + cust.LastName).Trim();
                                if (string.IsNullOrWhiteSpace(contactNumber))
                                    contactNumber = cust.ContactNumber ?? string.Empty;
                                if (string.IsNullOrWhiteSpace(contactEmail))
                                    contactEmail = cust.Email;
                            }
                        }

                        var entity = new CustomerInquiry
                        {
                            BranchId = branchId,
                            CustomerId = customerId,
                            ReferenceNumber = "INQ-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Random.Shared.Next(1000, 9999),
                            ContactName = string.IsNullOrWhiteSpace(contactName) ? "Walk-In" : contactName.Trim(),
                            ContactNumber = contactNumber ?? string.Empty,
                            ContactEmail = string.IsNullOrWhiteSpace(contactEmail) ? null : contactEmail.Trim(),
                            Subject = GetString(root, "Subject") ?? "Service Inquiry",
                            Description = GetString(root, "Description") ?? string.Empty,
                            Status = (InquiryStatus)GetInt(root, "Status", (int)InquiryStatus.New),
                            Remarks = GetString(root, "Remarks"),
                            FollowUpDate = GetDate(root, "FollowUpDate"),
                            CreatedBy = UserSession.UserId
                        };
                        db.CustomerInquiries.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "inquiries", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.BranchId, entity.CustomerId, CustomerSyncId = customerSyncId,
                            entity.ReferenceNumber, entity.ContactName,
                            entity.ContactNumber, entity.ContactEmail, entity.Subject, entity.Description,
                            Status = (int)entity.Status, entity.Remarks, entity.FollowUpDate, entity.LastFollowedUpAt,
                            entity.FollowUpCount, entity.IsDeleted
                        });
                        createdDto = MapInquiry(entity);
                        return true;
                    }
                    case "api/equipment":
                    {
                        int branchId = GetInt(root, "BranchId", await DefaultBranchIdAsync(db, ct));
                        int qty = Math.Max(1, GetInt(root, "TotalQuantity", 1));
                        string code = GetString(root, "EquipmentCode");
                        if (string.IsNullOrWhiteSpace(code))
                            code = "EQ-" + Random.Shared.Next(10000, 99999);
                        var entity = new Equipment
                        {
                            BranchId = branchId,
                            EquipmentCode = code.ToUpperInvariant(),
                            Name = GetString(root, "Name") ?? "Tool",
                            Category = GetString(root, "Category") ?? "General",
                            SerialNumber = GetString(root, "SerialNumber"),
                            Condition = GetString(root, "Condition") ?? "Good",
                            Status = (EquipmentStatus)GetInt(root, "Status", (int)EquipmentStatus.Available),
                            TotalQuantity = qty,
                            AvailableQuantity = qty,
                            CreatedBy = UserSession.UserId
                        };
                        db.Equipment.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "equipment", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.BranchId, entity.EquipmentCode, entity.Name,
                            entity.Category, entity.SerialNumber, entity.Condition,
                            Status = (int)entity.Status, entity.TotalQuantity, entity.AvailableQuantity, entity.IsDeleted
                        });
                        createdDto = new EquipmentDto
                        {
                            Id = entity.Id, BranchId = entity.BranchId, EquipmentCode = entity.EquipmentCode,
                            Name = entity.Name, Category = entity.Category, Condition = entity.Condition,
                            Status = entity.Status.ToString(), TotalQuantity = entity.TotalQuantity,
                            AvailableQuantity = entity.AvailableQuantity
                        };
                        return true;
                    }
                    case "api/feedback":
                    {
                        int branchId = GetInt(root, "BranchId", await DefaultBranchIdAsync(db, ct));
                        int customerId = GetInt(root, "CustomerId", 0);
                        if (customerId <= 0) return false;
                        var cust = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId, ct);
                        var entity = new CustomerFeedback
                        {
                            BranchId = branchId,
                            CustomerId = customerId,
                            RepairJobId = GetNullableInt(root, "RepairJobId"),
                            ReferenceNumber = "FB-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Random.Shared.Next(1000, 9999),
                            Category = GetString(root, "Category") ?? "Service Quality",
                            IsComplaint = GetBool(root, "IsComplaint", false),
                            Rating = GetNullableInt(root, "Rating"),
                            Subject = GetString(root, "Subject") ?? string.Empty,
                            Comments = GetString(root, "Comments") ?? string.Empty,
                            Status = (FeedbackStatus)GetInt(root, "Status", (int)FeedbackStatus.Open),
                            ResolutionNotes = GetString(root, "ResolutionNotes"),
                            CreatedBy = UserSession.UserId
                        };
                        db.CustomerFeedback.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "feedback", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.BranchId, CustomerSyncId = cust?.SyncId ?? Guid.Empty,
                            entity.ReferenceNumber, entity.Category, entity.IsComplaint, entity.Rating,
                            entity.Subject, entity.Comments, Status = (int)entity.Status, entity.ResolutionNotes, entity.IsDeleted
                        });
                        createdDto = new FeedbackDto
                        {
                            Id = entity.Id, BranchId = entity.BranchId, CustomerId = entity.CustomerId,
                            CustomerName = cust != null ? (cust.FirstName + " " + cust.LastName).Trim() : string.Empty,
                            ReferenceNumber = entity.ReferenceNumber, Category = entity.Category,
                            IsComplaint = entity.IsComplaint, Rating = entity.Rating,
                            Subject = entity.Subject, Comments = entity.Comments, Status = entity.Status.ToString()
                        };
                        return true;
                    }
                    case "api/payments":
                    {
                        int jobId = GetInt(root, "RepairJobId", 0);
                        int customerId = GetInt(root, "CustomerId", 0);
                        int branchId = GetInt(root, "BranchId", await DefaultBranchIdAsync(db, ct));
                        decimal amount = GetDecimal(root, "Amount", 0m);
                        if (jobId <= 0 || customerId <= 0 || amount <= 0m) return false;
                        var job = await db.RepairJobs.Include(j => j.Payments).FirstOrDefaultAsync(j => j.Id == jobId, ct);
                        var cust = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId, ct);
                        if (job == null) return false;

                        decimal alreadyPaid = job.Payments
                            .Where(p => p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial)
                            .Sum(p => p.Amount);
                        decimal remaining = Math.Max(0m, job.TotalCost - alreadyPaid - amount);
                        var payStatus = remaining > 0m ? PaymentStatus.Partial : PaymentStatus.Completed;
                        string refNo = "PAY-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Random.Shared.Next(1000, 9999);
                        string rcpNo = "RCP-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Random.Shared.Next(1000, 9999);

                        var payment = new Payment
                        {
                            BranchId = branchId,
                            CustomerId = customerId,
                            RepairJobId = jobId,
                            ReferenceNumber = refNo,
                            Amount = amount,
                            PaymentMethod = (PaymentMethod)GetInt(root, "PaymentMethod", (int)PaymentMethod.Cash),
                            Status = payStatus,
                            PaidAt = DateTime.UtcNow,
                            Notes = GetString(root, "Notes"),
                            CreatedBy = UserSession.UserId
                        };
                        db.Payments.Add(payment);
                        await db.SaveChangesAsync(ct);

                        var receipt = new Receipt
                        {
                            PaymentId = payment.Id,
                            ReceiptNumber = rcpNo,
                            IssuedAt = payment.PaidAt,
                            TotalAmount = payment.Amount,
                            CreatedBy = UserSession.UserId
                        };
                        db.Receipts.Add(receipt);

                        LocalUnitOfWork.EnqueueOutbox(db, "payments", payment.SyncId, "Create", new
                        {
                            payment.SyncId, payment.BranchId,
                            CustomerSyncId = cust?.SyncId ?? Guid.Empty,
                            RepairJobSyncId = job.SyncId,
                            payment.ReferenceNumber, ReceiptNumber = rcpNo,
                            payment.Amount, PaymentMethod = (int)payment.PaymentMethod,
                            Status = (int)payment.Status, payment.PaidAt, payment.Notes
                        });

                        createdDto = new PaymentDto
                        {
                            Id = payment.Id, ReferenceNumber = refNo, ReceiptNumber = rcpNo,
                            JobNumber = job.JobNumber,
                            CustomerName = cust != null ? (cust.FirstName + " " + cust.LastName).Trim() : string.Empty,
                            Amount = payment.Amount, RemainingBalance = remaining,
                            PaymentMethod = payment.PaymentMethod.ToString(), Status = payment.Status.ToString(),
                            PaidAt = payment.PaidAt
                        };
                        return true;
                    }
                    case "api/loyalty/programs":
                    {
                        bool isOwner = IsOwner();
                        var entity = new LoyaltyProgram
                        {
                            Name = GetString(root, "Name") ?? "Loyalty Program",
                            Description = GetString(root, "Description"),
                            PointsPerCurrencyUnit = GetDecimal(root, "PointsPerCurrencyUnit", 0.01m),
                            CurrencyValuePerPoint = GetDecimal(root, "CurrencyValuePerPoint", 1m),
                            MinimumRedeemablePoints = GetInt(root, "MinimumRedeemablePoints", 100),
                            ValidFrom = GetDate(root, "ValidFrom") ?? DateTime.UtcNow.Date,
                            ValidUntil = GetDate(root, "ValidUntil"),
                            BiBasis = GetString(root, "BiBasis") ?? "Customer Retention Rate",
                            BiFinding = GetString(root, "BiFinding"),
                            ExpectedOutcome = GetString(root, "ExpectedOutcome"),
                            ProposedByName = UserSession.Email,
                            ApprovalStatus = isOwner ? "Approved" : "Pending",
                            ApprovedByUserId = isOwner ? UserSession.UserId : (int?)null,
                            ApprovedByName = isOwner ? UserSession.Email : null,
                            ApprovedAt = isOwner ? DateTime.UtcNow : (DateTime?)null,
                            IsActive = isOwner,
                            CreatedBy = UserSession.UserId
                        };
                        db.LoyaltyPrograms.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "loyalty-programs", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.Name, entity.Description, entity.PointsPerCurrencyUnit,
                            entity.CurrencyValuePerPoint, entity.MinimumRedeemablePoints,
                            entity.ValidFrom, entity.ValidUntil, entity.BiBasis, entity.BiFinding,
                            entity.ApprovalStatus, entity.IsActive, entity.IsDeleted
                        });
                        createdDto = MapLoyaltyProgram(entity);
                        return true;
                    }
                    case "api/retention/discounts":
                    {
                        bool isOwner = IsOwner();
                        var entity = new DiscountPromotion
                        {
                            PromoCode = (GetString(root, "PromoCode") ?? ("PROMO-" + DateTime.UtcNow.ToString("MMdd"))).ToUpperInvariant(),
                            Name = GetString(root, "Name") ?? "Promotion",
                            Description = GetString(root, "Description"),
                            DiscountType = GetString(root, "DiscountType") ?? "Percentage",
                            DiscountValue = GetDecimal(root, "DiscountValue", 10m),
                            MinimumSpend = GetNullableDecimal(root, "MinimumSpend"),
                            EligibilityCriteria = GetString(root, "EligibilityCriteria") ?? "All Customers",
                            ValidFrom = GetDate(root, "ValidFrom") ?? DateTime.UtcNow.Date,
                            ValidUntil = GetDate(root, "ValidUntil"),
                            BiBasis = GetString(root, "BiBasis") ?? "Customer Retention Rate",
                            BiFinding = GetString(root, "BiFinding"),
                            ProposedByName = UserSession.Email,
                            ApprovalStatus = isOwner ? "Approved" : "Pending",
                            ApprovedByUserId = isOwner ? UserSession.UserId : (int?)null,
                            ApprovedByName = isOwner ? UserSession.Email : null,
                            ApprovedAt = isOwner ? DateTime.UtcNow : (DateTime?)null,
                            IsActive = isOwner,
                            CreatedBy = UserSession.UserId
                        };
                        db.DiscountPromotions.Add(entity);
                        await db.SaveChangesAsync(ct);
                        LocalUnitOfWork.EnqueueOutbox(db, "discounts", entity.SyncId, "Create", new
                        {
                            entity.SyncId, entity.PromoCode, entity.Name, entity.Description,
                            entity.DiscountType, entity.DiscountValue, entity.MinimumSpend,
                            entity.EligibilityCriteria, entity.ValidFrom, entity.ValidUntil,
                            entity.BiBasis, entity.BiFinding, entity.ApprovalStatus, entity.IsActive, entity.IsDeleted
                        });
                        createdDto = MapDiscount(entity);
                        return true;
                    }
                    default:
                        return false;
                }
            }, ct);

            return ok ? (true, createdDto is TDto typed ? typed : default) : (false, default);
        }

        public static async Task<bool> TrySoftDeleteOrRestoreAsync(
            string baseRoute,
            int id,
            bool isRestore,
            CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return false;
            string route = NormalizeRoute(baseRoute);
            string op = isRestore ? "Restore" : "SoftDelete";

            return await LocalUnitOfWork.ExecuteWithOutboxAsync(async db =>
            {
                switch (route)
                {
                    case "api/branches":
                        var br = await db.Branches.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (br == null) return false;
                        br.IsDeleted = !isRestore; br.IsActive = isRestore;
                        br.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "branches", br.SyncId, op, new { br.SyncId, br.Name, br.Code, br.Address, br.ContactNumber, br.Email, br.IsActive, br.IsDeleted });
                        return true;
                    case "api/inquiries":
                        var inq = await db.CustomerInquiries.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (inq == null) return false;
                        inq.IsDeleted = !isRestore;
                        inq.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "inquiries", inq.SyncId, op, new { inq.SyncId, inq.BranchId, inq.ReferenceNumber, inq.ContactName, inq.ContactNumber, inq.ContactEmail, inq.Subject, inq.Description, Status = (int)inq.Status, inq.IsDeleted });
                        return true;
                    case "api/equipment":
                        var eq = await db.Equipment.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (eq == null) return false;
                        eq.IsDeleted = !isRestore;
                        eq.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "equipment", eq.SyncId, op, new { eq.SyncId, eq.BranchId, eq.EquipmentCode, eq.Name, eq.Category, eq.Condition, Status = (int)eq.Status, eq.TotalQuantity, eq.AvailableQuantity, eq.IsDeleted });
                        return true;
                    case "api/feedback":
                        var fb = await db.CustomerFeedback.IgnoreQueryFilters().Include(x => x.Customer).FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (fb == null) return false;
                        fb.IsDeleted = !isRestore;
                        fb.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "feedback", fb.SyncId, op, new { fb.SyncId, fb.BranchId, CustomerSyncId = fb.Customer?.SyncId ?? Guid.Empty, fb.ReferenceNumber, fb.Category, fb.IsComplaint, fb.Rating, fb.Subject, fb.Comments, Status = (int)fb.Status, fb.IsDeleted });
                        return true;
                    case "api/loyalty/programs":
                        var lp = await db.LoyaltyPrograms.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (lp == null) return false;
                        lp.IsDeleted = !isRestore; lp.IsActive = isRestore;
                        lp.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "loyalty-programs", lp.SyncId, op, new { lp.SyncId, lp.Name, lp.PointsPerCurrencyUnit, lp.CurrencyValuePerPoint, lp.MinimumRedeemablePoints, lp.ValidFrom, lp.ValidUntil, lp.ApprovalStatus, lp.IsActive, lp.IsDeleted });
                        return true;
                    case "api/retention/discounts":
                        var dp = await db.DiscountPromotions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, ct);
                        if (dp == null) return false;
                        dp.IsDeleted = !isRestore;
                        dp.DeletedAt = isRestore ? null : DateTime.UtcNow;
                        LocalUnitOfWork.EnqueueOutbox(db, "discounts", dp.SyncId, op, new { dp.SyncId, dp.PromoCode, dp.Name, dp.DiscountType, dp.DiscountValue, dp.MinimumSpend, dp.EligibilityCriteria, dp.ValidFrom, dp.ValidUntil, dp.ApprovalStatus, dp.IsActive, dp.IsDeleted });
                        return true;
                    default:
                        return false;
                }
            }, ct);
        }

        public static async Task<List<LookupItem>> TryGetLookupAsync(string kind, CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return null;
            try
            {
                await using var db = LocalUnitOfWork.CreateContext();
                if (!await db.Database.CanConnectAsync(ct)) return null;

                switch (kind)
                {
                    case "branches":
                        return await db.Branches.AsNoTracking().Where(b => !b.IsDeleted && b.IsActive)
                            .OrderBy(b => b.Name)
                            .Select(b => new LookupItem { Value = b.Id.ToString(), Label = b.Name + " (" + b.Code + ")" })
                            .ToListAsync(ct);
                    case "customers":
                        return await db.Customers.AsNoTracking().Where(c => !c.IsDeleted && c.IsActive)
                            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
                            .Select(c => new LookupItem { Value = c.Id.ToString(), Label = (c.FirstName + " " + c.LastName).Trim() + " (" + c.CustomerCode + ")" })
                            .ToListAsync(ct);
                    case "vehicles":
                        return await db.Vehicles.Include(v => v.Customer).AsNoTracking().Where(v => !v.IsDeleted && v.IsActive)
                            .OrderBy(v => v.PlateNumber)
                            .Select(v => new LookupItem { Value = v.Id.ToString(), Label = v.PlateNumber + " - " + v.Year + " " + v.Make + " " + v.Model + " (" + (v.Customer.FirstName + " " + v.Customer.LastName).Trim() + ")" })
                            .ToListAsync(ct);
                    case "employees":
                        return await db.Employees.Include(e => e.Branch).AsNoTracking().Where(e => !e.IsDeleted && e.IsActive)
                            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                            .Select(e => new LookupItem { Value = e.Id.ToString(), Label = (e.FirstName + " " + e.LastName).Trim() + " - " + e.Position + " (" + e.Branch.Name + ")" })
                            .ToListAsync(ct);
                    case "mechanics":
                        return await db.Employees.Include(e => e.Branch).AsNoTracking()
                            .Where(e => !e.IsDeleted && e.IsActive && e.Position.ToLower().Contains("mechanic"))
                            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                            .Select(e => new LookupItem { Value = e.Id.ToString(), Label = (e.FirstName + " " + e.LastName).Trim() + " - " + e.Branch.Name })
                            .ToListAsync(ct);
                    case "repair-jobs":
                        return await db.RepairJobs.Include(r => r.Customer).Include(r => r.Vehicle).AsNoTracking()
                            .Where(r => !r.IsDeleted)
                            .OrderByDescending(r => r.CreatedAt).Take(100)
                            .Select(r => new LookupItem { Value = r.Id.ToString(), Label = r.JobNumber + " - " + (r.Customer.FirstName + " " + r.Customer.LastName).Trim() + " (" + r.Vehicle.PlateNumber + ") [" + r.Status + "]" })
                            .ToListAsync(ct);
                    default:
                        return null;
                }
            }
            catch
            {
                return null;
            }
        }

        private static async Task<PagedResultDto<BranchDto>> GetBranchesAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, CancellationToken ct)
        {
            var q = (includeArchived ? db.Branches.IgnoreQueryFilters() : db.Branches.AsQueryable()).AsNoTracking();
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(b => b.Name.ToLower().Contains(term) || b.Code.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var items = await q.OrderBy(b => b.Name).Skip((page - 1) * size).Take(size)
                .Select(b => new BranchDto
                {
                    Id = b.Id, Name = b.Name, Code = b.Code, Address = b.Address,
                    ContactNumber = b.ContactNumber, Email = b.Email,
                    IsActive = b.IsActive, IsDeleted = b.IsDeleted, CreatedAt = b.CreatedAt
                }).ToListAsync(ct);
            return new PagedResultDto<BranchDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<EmployeeDto>> GetEmployeesAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, Dictionary<string, string> extra, CancellationToken ct)
        {
            var q = (includeArchived ? db.Employees.IgnoreQueryFilters() : db.Employees.AsQueryable()).Include(e => e.Branch).AsNoTracking();
            if (TryGetExtraInt(extra, "branchId", out int bid)) q = q.Where(e => e.BranchId == bid);
            if (extra != null && extra.TryGetValue("roleName", out string rn) && !string.IsNullOrWhiteSpace(rn))
            {
                string roleLower = rn.Trim().ToLowerInvariant();
                q = q.Where(e => e.Position.ToLower() == roleLower);
            }
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(e => e.FirstName.ToLower().Contains(term) || e.LastName.ToLower().Contains(term) || e.EmployeeCode.ToLower().Contains(term) || e.Email.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var items = await q.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).Skip((page - 1) * size).Take(size)
                .Select(e => new EmployeeDto
                {
                    Id = e.Id, UserId = e.UserId, BranchId = e.BranchId, BranchName = e.Branch.Name,
                    EmployeeCode = e.EmployeeCode, FirstName = e.FirstName, LastName = e.LastName,
                    Email = e.Email, ContactNumber = e.ContactNumber, Position = e.Position,
                    Specialization = e.Specialization, RoleName = e.Position,
                    IsActive = e.IsActive, IsDeleted = e.IsDeleted
                }).ToListAsync(ct);
            return new PagedResultDto<EmployeeDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        public static async Task<bool> TryLogInquiryFollowUpAsync(
            int inquiryId,
            string remarks,
            DateTime? nextFollowUpDate,
            int? status,
            CancellationToken ct = default)
        {
            if (!LocalUnitOfWork.IsConfigured || UserSession.IsPlatformUser) return false;
            return await LocalUnitOfWork.ExecuteWithOutboxAsync(async db =>
            {
                var inquiry = await db.CustomerInquiries.FirstOrDefaultAsync(x => x.Id == inquiryId, ct);
                if (inquiry == null) return false;

                string note = (remarks ?? string.Empty).Trim();
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                string entry = string.Format("[Follow-up #{0} @ {1}] {2}", inquiry.FollowUpCount + 1, stamp, note);

                inquiry.Remarks = string.IsNullOrWhiteSpace(inquiry.Remarks)
                    ? entry
                    : inquiry.Remarks + "\n" + entry;
                inquiry.FollowUpCount++;
                inquiry.LastFollowedUpAt = DateTime.UtcNow;
                inquiry.FollowUpDate = nextFollowUpDate;
                if (status.HasValue)
                    inquiry.Status = (InquiryStatus)status.Value;
                else if (inquiry.Status == InquiryStatus.New)
                    inquiry.Status = InquiryStatus.InProgress;
                inquiry.UpdatedBy = UserSession.UserId;

                Guid? customerSyncId = null;
                if (inquiry.CustomerId.HasValue)
                {
                    customerSyncId = await db.Customers.IgnoreQueryFilters().AsNoTracking()
                        .Where(c => c.Id == inquiry.CustomerId.Value)
                        .Select(c => (Guid?)c.SyncId)
                        .FirstOrDefaultAsync(ct);
                }

                LocalUnitOfWork.EnqueueOutbox(db, "inquiries", inquiry.SyncId, "Update", new
                {
                    inquiry.SyncId, inquiry.BranchId, inquiry.CustomerId, CustomerSyncId = customerSyncId,
                    inquiry.ReferenceNumber, inquiry.ContactName, inquiry.ContactNumber, inquiry.ContactEmail,
                    inquiry.Subject, inquiry.Description, Status = (int)inquiry.Status,
                    inquiry.Remarks, inquiry.FollowUpDate, inquiry.LastFollowedUpAt, inquiry.FollowUpCount, inquiry.IsDeleted
                });
                return true;
            }, ct);
        }

        private static async Task<PagedResultDto<InquiryDto>> GetInquiriesAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, Dictionary<string, string> extra, CancellationToken ct)
        {
            var q = (includeArchived ? db.CustomerInquiries.IgnoreQueryFilters() : db.CustomerInquiries.AsQueryable()).AsNoTracking();
            if (TryGetExtraInt(extra, "branchId", out int bid)) q = q.Where(x => x.BranchId == bid);
            if (extra != null && extra.TryGetValue("status", out string st) && Enum.TryParse<InquiryStatus>(st, true, out var parsedStatus))
                q = q.Where(x => x.Status == parsedStatus);
            if (extra != null && extra.TryGetValue("isConverted", out string conv) && bool.TryParse(conv, out bool isConv))
                q = isConv ? q.Where(x => x.CustomerId != null) : q.Where(x => x.CustomerId == null);
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(x => x.ReferenceNumber.ToLower().Contains(term) || x.ContactName.ToLower().Contains(term) || x.Subject.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var rows = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
            return new PagedResultDto<InquiryDto> { Items = rows.Select(MapInquiry).ToList(), TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<EquipmentDto>> GetEquipmentAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, Dictionary<string, string> extra, CancellationToken ct)
        {
            var q = (includeArchived ? db.Equipment.IgnoreQueryFilters() : db.Equipment.AsQueryable()).Include(e => e.Branch).AsNoTracking();
            if (TryGetExtraInt(extra, "branchId", out int bid)) q = q.Where(e => e.BranchId == bid);
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(e => e.Name.ToLower().Contains(term) || e.EquipmentCode.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var items = await q.OrderBy(e => e.Name).Skip((page - 1) * size).Take(size)
                .Select(e => new EquipmentDto
                {
                    Id = e.Id, BranchId = e.BranchId, BranchName = e.Branch.Name,
                    EquipmentCode = e.EquipmentCode, Name = e.Name, Category = e.Category,
                    Condition = e.Condition, Status = e.Status.ToString(),
                    TotalQuantity = e.TotalQuantity, AvailableQuantity = e.AvailableQuantity, IsDeleted = e.IsDeleted
                }).ToListAsync(ct);
            return new PagedResultDto<EquipmentDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<PaymentDto>> GetPaymentsAsync(LocalDbContext db, int page, int size, string term, Dictionary<string, string> extra, CancellationToken ct)
        {
            var q = db.Payments.Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob).Include(p => p.Receipt).AsNoTracking();
            if (TryGetExtraInt(extra, "branchId", out int bid)) q = q.Where(p => p.BranchId == bid);
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(p => p.ReferenceNumber.ToLower().Contains(term) || p.RepairJob.JobNumber.ToLower().Contains(term) || (p.Customer.FirstName + " " + p.Customer.LastName).ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(p => p.PaidAt).Skip((page - 1) * size).Take(size)
                .Select(p => new PaymentDto
                {
                    Id = p.Id, BranchName = p.Branch.Name,
                    CustomerName = (p.Customer.FirstName + " " + p.Customer.LastName).Trim(),
                    JobNumber = p.RepairJob.JobNumber, ReferenceNumber = p.ReferenceNumber,
                    ReceiptNumber = p.Receipt != null ? p.Receipt.ReceiptNumber : null,
                    Amount = p.Amount, RemainingBalance = 0m,
                    PaymentMethod = p.PaymentMethod.ToString(), Status = p.Status.ToString(), PaidAt = p.PaidAt
                }).ToListAsync(ct);
            return new PagedResultDto<PaymentDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<FeedbackDto>> GetFeedbackAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, Dictionary<string, string> extra, CancellationToken ct)
        {
            var q = (includeArchived ? db.CustomerFeedback.IgnoreQueryFilters() : db.CustomerFeedback.AsQueryable()).Include(f => f.Customer).AsNoTracking();
            if (extra != null && extra.TryGetValue("isComplaint", out string cmp) && bool.TryParse(cmp, out bool isCmp))
                q = q.Where(f => f.IsComplaint == isCmp);
            if (TryGetExtraInt(extra, "branchId", out int bid)) q = q.Where(f => f.BranchId == bid);
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(f => f.ReferenceNumber.ToLower().Contains(term) || f.Subject.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(f => f.CreatedAt).Skip((page - 1) * size).Take(size)
                .Select(f => new FeedbackDto
                {
                    Id = f.Id, BranchId = f.BranchId, CustomerId = f.CustomerId,
                    CustomerName = (f.Customer.FirstName + " " + f.Customer.LastName).Trim(),
                    ReferenceNumber = f.ReferenceNumber, Category = f.Category, IsComplaint = f.IsComplaint,
                    Rating = f.Rating, Subject = f.Subject, Comments = f.Comments,
                    Status = f.Status.ToString(), ResolutionNotes = f.ResolutionNotes, IsDeleted = f.IsDeleted, CreatedAt = f.CreatedAt
                }).ToListAsync(ct);
            return new PagedResultDto<FeedbackDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<LoyaltyProgramDto>> GetLoyaltyProgramsAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, CancellationToken ct)
        {
            var q = (includeArchived ? db.LoyaltyPrograms.IgnoreQueryFilters() : db.LoyaltyPrograms.AsQueryable()).AsNoTracking();
            if (!string.IsNullOrWhiteSpace(term)) q = q.Where(p => p.Name.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var rows = await q.OrderByDescending(p => p.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
            return new PagedResultDto<LoyaltyProgramDto> { Items = rows.Select(MapLoyaltyProgram).ToList(), TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<DiscountPromotionDto>> GetDiscountsAsync(LocalDbContext db, int page, int size, string term, bool includeArchived, CancellationToken ct)
        {
            var q = (includeArchived ? db.DiscountPromotions.IgnoreQueryFilters() : db.DiscountPromotions.AsQueryable()).AsNoTracking();
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(d => d.PromoCode.ToLower().Contains(term) || d.Name.ToLower().Contains(term));
            int total = await q.CountAsync(ct);
            var rows = await q.OrderByDescending(d => d.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
            return new PagedResultDto<DiscountPromotionDto> { Items = rows.Select(MapDiscount).ToList(), TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static async Task<PagedResultDto<TenantAuditLogItemDto>> GetAuditLogsAsync(LocalDbContext db, int page, int size, string term, CancellationToken ct)
        {
            var q = db.TenantAuditLogs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(term))
                q = q.Where(l => l.Action.ToLower().Contains(term) || (l.Details != null && l.Details.ToLower().Contains(term)));
            int total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(l => l.OccurredAt).Skip((page - 1) * size).Take(size)
                .Select(l => new TenantAuditLogItemDto
                {
                    Id = l.Id, BranchId = l.BranchId, ActorEmail = l.ActorEmail, Action = l.Action,
                    EntityName = l.EntityName, EntityId = l.EntityId, Details = l.Details, OccurredAt = l.OccurredAt
                }).ToListAsync(ct);
            return new PagedResultDto<TenantAuditLogItemDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
        }

        private static InquiryDto MapInquiry(CustomerInquiry x) => new InquiryDto
        {
            Id = x.Id, SyncId = x.SyncId, BranchId = x.BranchId, CustomerId = x.CustomerId,
            ReferenceNumber = x.ReferenceNumber, ContactName = x.ContactName,
            ContactNumber = x.ContactNumber, ContactEmail = x.ContactEmail,
            Subject = x.Subject, Description = x.Description, Status = x.Status.ToString(),
            Remarks = x.Remarks, FollowUpDate = x.FollowUpDate, LastFollowedUpAt = x.LastFollowedUpAt,
            FollowUpCount = x.FollowUpCount, IsDeleted = x.IsDeleted, CreatedAt = x.CreatedAt
        };

        private static LoyaltyProgramDto MapLoyaltyProgram(LoyaltyProgram p) => new LoyaltyProgramDto
        {
            Id = p.Id, Name = p.Name, Description = p.Description,
            PointsPerCurrencyUnit = p.PointsPerCurrencyUnit, CurrencyValuePerPoint = p.CurrencyValuePerPoint,
            MinimumRedeemablePoints = p.MinimumRedeemablePoints, CreatedAt = p.CreatedAt,
            ValidFrom = p.ValidFrom, ValidUntil = p.ValidUntil, BiBasis = p.BiBasis,
            BiFinding = p.BiFinding, ExpectedOutcome = p.ExpectedOutcome,
            ApprovalStatus = p.ApprovalStatus, ProposedByName = p.ProposedByName,
            ApprovedByName = p.ApprovedByName, ApprovedAt = p.ApprovedAt,
            ApprovalRemarks = p.ApprovalRemarks, IsActive = p.IsActive, IsDeleted = p.IsDeleted
        };

        private static DiscountPromotionDto MapDiscount(DiscountPromotion d) => new DiscountPromotionDto
        {
            Id = d.Id, PromoCode = d.PromoCode, Name = d.Name, Description = d.Description,
            DiscountType = d.DiscountType, DiscountValue = d.DiscountValue, MinimumSpend = d.MinimumSpend,
            EligibilityCriteria = d.EligibilityCriteria, CreatedAt = d.CreatedAt,
            ValidFrom = d.ValidFrom, ValidUntil = d.ValidUntil, BiBasis = d.BiBasis,
            BiFinding = d.BiFinding, ExpectedOutcome = d.ExpectedOutcome,
            ApprovalStatus = d.ApprovalStatus, ProposedByName = d.ProposedByName,
            ApprovedByName = d.ApprovedByName, ApprovedAt = d.ApprovedAt,
            ApprovalRemarks = d.ApprovalRemarks, IsActive = d.IsActive,
            TimesApplied = d.TimesApplied, IsDeleted = d.IsDeleted
        };

        private static async Task<int> DefaultBranchIdAsync(LocalDbContext db, CancellationToken ct)
            => await db.Branches.AsNoTracking().Where(b => !b.IsDeleted).OrderBy(b => b.Id).Select(b => b.Id).FirstOrDefaultAsync(ct);

        private static bool IsOwner() =>
            UserSession.Roles != null && UserSession.Roles.Any(r => string.Equals(r, "Owner", StringComparison.OrdinalIgnoreCase));

        private static bool TryGetExtraInt(Dictionary<string, string> extra, string key, out int value)
        {
            value = 0;
            return extra != null && extra.TryGetValue(key, out string raw) && int.TryParse(raw, out value);
        }

        private static string GetString(JsonElement el, string name)
        {
            foreach (var p in el.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                    return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : (p.Value.ValueKind == JsonValueKind.Null ? null : p.Value.ToString());
            return null;
        }

        private static int GetInt(JsonElement el, string name, int fallback)
            => GetNullableInt(el, name) ?? fallback;

        private static int? GetNullableInt(JsonElement el, string name)
        {
            foreach (var p in el.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetInt32(out int v)) return v;
                    if (p.Value.ValueKind == JsonValueKind.String && int.TryParse(p.Value.GetString(), out int sv)) return sv;
                }
            return null;
        }

        private static decimal GetDecimal(JsonElement el, string name, decimal fallback)
            => GetNullableDecimal(el, name) ?? fallback;

        private static decimal? GetNullableDecimal(JsonElement el, string name)
        {
            foreach (var p in el.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetDecimal(out decimal v)) return v;
                    if (p.Value.ValueKind == JsonValueKind.String && decimal.TryParse(p.Value.GetString(), out decimal sv)) return sv;
                }
            return null;
        }

        private static bool GetBool(JsonElement el, string name, bool fallback)
        {
            foreach (var p in el.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (p.Value.ValueKind == JsonValueKind.True) return true;
                    if (p.Value.ValueKind == JsonValueKind.False) return false;
                }
            return fallback;
        }

        private static DateTime? GetDate(JsonElement el, string name)
        {
            string s = GetString(el, name);
            return !string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out DateTime dt) ? dt.Date : (DateTime?)null;
        }
    }
}
#endif
