using AutoResync.api.DTOs.Platform.AuditLogs;
using AutoResync.api.DTOs.Platform.PlatformUsers;
using AutoResync.api.DTOs.Platform.Subscriptions;
using AutoResync.api.DTOs.Platform.Terms;
using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.api.Interfaces.Platform;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Platform;

public sealed class PlatformAdminService : IPlatformAdminService
{
    private readonly PlatformDbContext _db;
    private readonly IAccountDirectoryService _accountDirectoryService;
    private readonly IPasswordHasher _passwordHasher;

    public PlatformAdminService(
        PlatformDbContext db,
        IAccountDirectoryService accountDirectoryService,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _accountDirectoryService = accountDirectoryService;
        _passwordHasher = passwordHasher;
    }

    public async Task<PlatformOverviewDto> GetOverviewAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var soon = now.AddDays(14);

        var tenants = await _db.Tenants.AsNoTracking().ToListAsync(ct);
        var subs = await _db.Subscriptions
            .Include(s => s.Tenant)
            .Include(s => s.SubscriptionPlan)
            .AsNoTracking()
            .ToListAsync(ct);
        var payments = await _db.SubscriptionPayments
            .Include(p => p.Subscription)
                .ThenInclude(s => s.Tenant)
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Completed)
            .ToListAsync(ct);
        var platformUsers = await _db.PlatformUsers.AsNoTracking().ToListAsync(ct);

        // 6 Platform BI Charts
        var revByMonth = payments
            .GroupBy(p => p.PaidAt.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Sum(x => x.Amount) })
            .ToList();

        var tenantsByStatus = tenants
            .GroupBy(t => t.Status.ToString())
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
            .ToList();

        var subsByPlan = subs
            .GroupBy(s => s.SubscriptionPlan?.Name ?? "Unknown")
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
            .ToList();

        var subsByBilling = subs
            .GroupBy(s => s.BillingPeriod.ToString())
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
            .ToList();

        var subsByStatus = subs
            .GroupBy(s => s.Status.ToString())
            .OrderByDescending(g => g.Count())
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
            .ToList();

        var tenantsByMonth = tenants
            .GroupBy(t => t.CreatedAt.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new ChartPointDto { Label = g.Key, Value = g.Count() })
            .ToList();

        var charts = new List<DashboardChartItemDto>
        {
            new()
            {
                ChartType = "Line",
                Data = new BiChartResponseDto
                {
                    Title = "Subscription Revenue Trend",
                    Subtitle = "Monthly completed SaaS subscription payments (₱)",
                    PrimarySeriesName = "Revenue (₱)",
                    Points = revByMonth
                }
            },
            new()
            {
                ChartType = "Doughnut",
                Data = new BiChartResponseDto
                {
                    Title = "Companies by Status",
                    Subtitle = $"Distribution across {tenants.Count} registered company(ies)",
                    PrimarySeriesName = "Companies",
                    Points = tenantsByStatus
                }
            },
            new()
            {
                ChartType = "Column",
                Data = new BiChartResponseDto
                {
                    Title = "Subscriptions by Plan",
                    Subtitle = "Active & historical plan adoption across companies",
                    PrimarySeriesName = "Subscriptions",
                    Points = subsByPlan
                }
            },
            new()
            {
                ChartType = "Bar",
                Data = new BiChartResponseDto
                {
                    Title = "Subscriptions by Billing Period",
                    Subtitle = "Monthly vs. Quarterly vs. Yearly billing mix",
                    PrimarySeriesName = "Subscriptions",
                    Points = subsByBilling
                }
            },
            new()
            {
                ChartType = "Column",
                Data = new BiChartResponseDto
                {
                    Title = "Subscription Status Breakdown",
                    Subtitle = "Active, Trial, Suspended, Expired & Cancelled counts",
                    PrimarySeriesName = "Subscriptions",
                    Points = subsByStatus
                }
            },
            new()
            {
                ChartType = "Line",
                Data = new BiChartResponseDto
                {
                    Title = "Company Onboarding Trend",
                    Subtitle = "New automotive repair shops onboarded per month",
                    PrimarySeriesName = "New Companies",
                    Points = tenantsByMonth
                }
            }
        };

        var kpiDetails = new Dictionary<string, List<PlatformKpiDetailRowDto>>
        {
            ["TotalTenants"] = tenants.OrderByDescending(t => t.CreatedAt).Select(t => new PlatformKpiDetailRowDto
            {
                Col1 = t.CompanyName,
                Col2 = t.BusinessEmail,
                Col3 = t.Status.ToString(),
                Col4 = t.CreatedAt.ToString("MM-dd-yyyy")
            }).ToList(),
            ["ActiveTenants"] = tenants.Where(t => t.Status == TenantStatus.Active).Select(t => new PlatformKpiDetailRowDto
            {
                Col1 = t.CompanyName,
                Col2 = t.BusinessEmail,
                Col3 = t.ContactNumber,
                Col4 = t.CreatedAt.ToString("MM-dd-yyyy")
            }).ToList(),
            ["SuspendedTenants"] = tenants.Where(t => t.Status == TenantStatus.Suspended).Select(t => new PlatformKpiDetailRowDto
            {
                Col1 = t.CompanyName,
                Col2 = t.SuspensionReason ?? "Suspended",
                Col3 = t.BusinessEmail,
                Col4 = t.SuspendedAt?.ToString("MM-dd-yyyy") ?? "-"
            }).ToList(),
            ["ActiveSubscriptions"] = subs.Where(s => s.Status == SubscriptionStatus.Active).Select(s => new PlatformKpiDetailRowDto
            {
                Col1 = s.Tenant?.CompanyName ?? "-",
                Col2 = s.SubscriptionPlan?.Name ?? "-",
                Col3 = $"{s.BillingPeriod} (₱{s.PriceAmount:N2})",
                Col4 = "Ends " + s.EndDate.ToString("MM-dd-yyyy")
            }).ToList(),
            ["ExpiringSoonSubscriptions"] = subs.Where(s => s.Status == SubscriptionStatus.Active && s.EndDate >= now && s.EndDate <= soon).Select(s => new PlatformKpiDetailRowDto
            {
                Col1 = s.Tenant?.CompanyName ?? "-",
                Col2 = s.SubscriptionPlan?.Name ?? "-",
                Col3 = s.BillingPeriod.ToString(),
                Col4 = "Ends " + s.EndDate.ToString("MM-dd-yyyy")
            }).ToList(),
            ["TotalSubscriptionRevenue"] = payments.OrderByDescending(p => p.PaidAt).Take(50).Select(p => new PlatformKpiDetailRowDto
            {
                Col1 = p.ReferenceNumber,
                Col2 = p.Subscription?.Tenant?.CompanyName ?? "-",
                Col3 = $"₱{p.Amount:N2} ({p.PaymentMethod})",
                Col4 = p.PaidAt.ToString("MM-dd-yyyy")
            }).ToList(),
            ["PlatformUsersCount"] = platformUsers.Select(u => new PlatformKpiDetailRowDto
            {
                Col1 = $"{u.FirstName} {u.LastName}".Trim(),
                Col2 = u.Email,
                Col3 = u.RoleName,
                Col4 = u.Status.ToString()
            }).ToList()
        };

        return new PlatformOverviewDto
        {
            TotalTenants = tenants.Count,
            ActiveTenants = tenants.Count(t => t.Status == TenantStatus.Active),
            SuspendedTenants = tenants.Count(t => t.Status == TenantStatus.Suspended),
            ActiveSubscriptions = subs.Count(s => s.Status == SubscriptionStatus.Active),
            ExpiringSoonSubscriptions = subs.Count(s => s.Status == SubscriptionStatus.Active && s.EndDate >= now && s.EndDate <= soon),
            TotalSubscriptionRevenue = payments.Sum(p => p.Amount),
            PlatformUsersCount = platformUsers.Count,
            Charts = charts,
            KpiDetails = kpiDetails
        };
    }

    // ─── Platform Users ───────────────────────────────────────────
    public async Task<PagedResult<PlatformUserDto>> GetPlatformUsersAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.PlatformUsers.IgnoreQueryFilters() : _db.PlatformUsers.AsQueryable();
        q = q.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(u => u.FirstName.ToLower().Contains(term) || u.LastName.ToLower().Contains(term) || u.Email.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(u => u.LastName).Skip((page - 1) * size).Take(size)
            .Select(u => MapUser(u)).ToListAsync(ct);
        return new PagedResult<PlatformUserDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<PlatformUserDto> CreatePlatformUserAsync(CreatePlatformUserRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        await _accountDirectoryService.EnsureEmailAvailableAsync(request.Email, ct);

        var user = new PlatformUser
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            NormalizedEmail = _accountDirectoryService.NormalizeEmail(request.Email),
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            RoleName = string.IsNullOrWhiteSpace(request.RoleName) ? SystemRoles.SuperAdmin : request.RoleName.Trim(),
            Status = AccountStatus.Active,
            CreatedBy = actorUserId
        };

        _db.PlatformUsers.Add(user);
        await _db.SaveChangesAsync(ct);

        await _accountDirectoryService.RegisterPlatformAccountAsync(user.Email, user.Id, ct);
        await AuditAsync(actorUserId, "PlatformUser.Created", nameof(PlatformUser), user.Id, $"Created platform user '{user.Email}'.", ct);
        return MapUser(user);
    }

    public async Task<PlatformUserDto> UpdatePlatformUserAsync(int id, UpdatePlatformUserRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(nameof(PlatformUser), id);
        if (actorUserId == id) throw new DomainException("You cannot edit your own active Super Admin account.");

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Status = request.Status;
        user.UpdatedBy = actorUserId;

        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "PlatformUser.Updated", nameof(PlatformUser), id, $"Updated platform user '{user.Email}'.", ct);
        return MapUser(user);
    }

    public async Task SoftDeletePlatformUserAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(nameof(PlatformUser), id);
        if (actorUserId == id) throw new DomainException("You cannot deactivate your own active Super Admin account.");

        user.IsDeleted = true;
        user.Status = AccountStatus.Inactive;
        user.DeletedAt = DateTime.UtcNow;
        user.DeletedBy = actorUserId;
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "PlatformUser.SoftDeleted", nameof(PlatformUser), id, $"Deactivated platform user '{user.Email}'.", ct);
    }

    public async Task RestorePlatformUserAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(nameof(PlatformUser), id);

        user.IsDeleted = false;
        user.Status = AccountStatus.Active;
        user.DeletedAt = null;
        user.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "PlatformUser.Restored", nameof(PlatformUser), id, $"Restored platform user '{user.Email}'.", ct);
    }

    // ─── Subscription Plans ───────────────────────────────────────
    public async Task<PagedResult<SubscriptionPlanDto>> GetPlansAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.SubscriptionPlans.IgnoreQueryFilters() : _db.SubscriptionPlans.AsQueryable();
        q = q.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(term) || p.Code.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(p => p.MonthlyPrice).Skip((page - 1) * size).Take(size)
            .Select(p => MapPlan(p)).ToListAsync(ct);
        return new PagedResult<SubscriptionPlanDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<SubscriptionPlanDto> CreatePlanAsync(SaveSubscriptionPlanRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(request.Code)
            ? $"PLAN-{Random.Shared.Next(1000, 9999)}"
            : request.Code.Trim().ToUpperInvariant();
        if (await _db.SubscriptionPlans.IgnoreQueryFilters().AnyAsync(p => p.Code == code, ct))
            throw new ConflictException($"Plan code '{code}' already exists.");

        var plan = new SubscriptionPlan
        {
            Name = request.Name.Trim(),
            Code = code,
            Description = request.Description?.Trim(),
            MonthlyPrice = request.MonthlyPrice,
            QuarterlyPrice = request.QuarterlyPrice,
            YearlyPrice = request.YearlyPrice,
            MaxBranches = request.MaxBranches,
            MaxUsers = request.MaxUsers,
            IsActive = request.IsActive,
            CreatedBy = actorUserId
        };

        _db.SubscriptionPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "SubscriptionPlan.Created", nameof(SubscriptionPlan), plan.Id, $"Created plan '{plan.Name}'.", ct);
        return MapPlan(plan);
    }

    public async Task<SubscriptionPlanDto> UpdatePlanAsync(int id, SaveSubscriptionPlanRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), id);

        plan.Name = request.Name.Trim();
        plan.Description = request.Description?.Trim();
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.QuarterlyPrice = request.QuarterlyPrice;
        plan.YearlyPrice = request.YearlyPrice;
        plan.MaxBranches = request.MaxBranches;
        plan.MaxUsers = request.MaxUsers;
        plan.IsActive = request.IsActive;
        plan.UpdatedBy = actorUserId;

        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "SubscriptionPlan.Updated", nameof(SubscriptionPlan), id, $"Updated plan '{plan.Name}'.", ct);
        return MapPlan(plan);
    }

    public async Task SoftDeletePlanAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), id);
        plan.IsDeleted = true;
        plan.IsActive = false;
        plan.DeletedAt = DateTime.UtcNow;
        plan.DeletedBy = actorUserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestorePlanAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var plan = await _db.SubscriptionPlans.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), id);
        plan.IsDeleted = false;
        plan.IsActive = true;
        plan.DeletedAt = null;
        plan.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    // ─── Subscriptions & Payments ─────────────────────────────────
    public async Task<PagedResult<SubscriptionDto>> GetSubscriptionsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.Subscriptions.IgnoreQueryFilters() : _db.Subscriptions.AsQueryable();
        q = q.Include(s => s.Tenant).Include(s => s.SubscriptionPlan).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(s => s.Tenant.CompanyName.ToLower().Contains(term) || s.SubscriptionPlan.Name.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(s => s.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(s => MapSub(s)).ToListAsync(ct);
        return new PagedResult<SubscriptionDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<SubscriptionDto> CreateSubscriptionAsync(CreateSubscriptionRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var hasActive = await _db.Subscriptions.AnyAsync(
            s => s.TenantId == request.TenantId && s.Status == SubscriptionStatus.Active,
            ct);
        if (hasActive)
        {
            throw new ConflictException("This company already has an active subscription. Use 'Change Plan / Billing' to update it instead.");
        }

        var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), request.SubscriptionPlanId);

        var start = DateTime.UtcNow;
        var (price, end) = request.BillingPeriod switch
        {
            BillingPeriod.Quarterly => (plan.QuarterlyPrice, start.AddMonths(3)),
            BillingPeriod.Yearly => (plan.YearlyPrice, start.AddYears(1)),
            _ => (plan.MonthlyPrice, start.AddMonths(1))
        };

        var sub = new Subscription
        {
            TenantId = request.TenantId,
            SubscriptionPlanId = plan.Id,
            BillingPeriod = request.BillingPeriod,
            Status = SubscriptionStatus.Active,
            StartDate = start,
            EndDate = end,
            PriceAmount = price,
            AutoRenew = request.AutoRenew,
            Notes = request.Notes?.Trim(),
            CreatedBy = actorUserId
        };

        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "Subscription.Created", nameof(Subscription), sub.Id, $"Created {plan.Name} subscription for Tenant #{sub.TenantId}.", ct);

        var loaded = await _db.Subscriptions.Include(s => s.Tenant).Include(s => s.SubscriptionPlan).AsNoTracking().FirstAsync(s => s.Id == sub.Id, ct);
        return MapSub(loaded);
    }

    public async Task<SubscriptionDto> ChangeSubscriptionPlanAsync(
        int subscriptionId,
        ChangeSubscriptionPlanRequestDto request,
        int? actorUserId,
        CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions
            .Include(s => s.SubscriptionPlan)
            .Include(s => s.Tenant)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, ct)
            ?? throw new NotFoundException(nameof(Subscription), subscriptionId);

        var newPlan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), request.SubscriptionPlanId);

        var oldSummary = $"{sub.SubscriptionPlan?.Name} ({sub.BillingPeriod}, ₱{sub.PriceAmount:N2})";
        var now = DateTime.UtcNow;
        var (newPrice, newEnd) = request.BillingPeriod switch
        {
            BillingPeriod.Quarterly => (newPlan.QuarterlyPrice, now.AddMonths(3)),
            BillingPeriod.Yearly => (newPlan.YearlyPrice, now.AddYears(1)),
            _ => (newPlan.MonthlyPrice, now.AddMonths(1))
        };

        var prevStatus = sub.Status;
        sub.SubscriptionPlanId = newPlan.Id;
        sub.BillingPeriod = request.BillingPeriod;
        sub.PriceAmount = newPrice;
        sub.StartDate = now;
        sub.EndDate = newEnd;
        sub.AutoRenew = request.AutoRenew;
        sub.Status = SubscriptionStatus.Active;
        sub.Notes = string.IsNullOrWhiteSpace(request.Notes) ? sub.Notes : request.Notes.Trim();
        sub.UpdatedBy = actorUserId;

        var newSummary = $"{newPlan.Name} ({request.BillingPeriod}, ₱{newPrice:N2})";
        _db.SubscriptionHistory.Add(new SubscriptionHistory
        {
            SubscriptionId = sub.Id,
            PreviousStatus = prevStatus,
            NewStatus = SubscriptionStatus.Active,
            Action = "PlanChanged",
            Remarks = $"Changed from {oldSummary} to {newSummary}. {request.Notes}".Trim()
        });

        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "Subscription.PlanChanged", nameof(Subscription), sub.Id,
            $"Changed Tenant #{sub.TenantId} ({sub.Tenant?.CompanyName}) from {oldSummary} to {newSummary}.", ct);

        var loaded = await _db.Subscriptions.Include(s => s.Tenant).Include(s => s.SubscriptionPlan).AsNoTracking().FirstAsync(s => s.Id == sub.Id, ct);
        return MapSub(loaded);
    }

    public async Task RecordSubscriptionPaymentAsync(int subscriptionId, RecordSubscriptionPaymentRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct)
            ?? throw new NotFoundException(nameof(Subscription), subscriptionId);

        if (request.Amount <= 0)
        {
            throw new DomainException("Payment amount must be greater than zero.");
        }

        if (request.Amount < sub.PriceAmount)
        {
            throw new DomainException(
                $"Full payment of ₱{sub.PriceAmount:N2} is required to renew this subscription. Partial payments are not accepted.");
        }

        var refNo = $"SUBPAY-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        _db.SubscriptionPayments.Add(new SubscriptionPayment
        {
            SubscriptionId = sub.Id,
            ReferenceNumber = refNo,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Status = PaymentStatus.Completed,
            PaidAt = DateTime.UtcNow,
            Notes = request.Notes?.Trim(),
            CreatedBy = actorUserId
        });

        // Auto-extend EndDate and reactivate subscription on payment
        var prevStatus = sub.Status;
        var baseDate = sub.EndDate > DateTime.UtcNow ? sub.EndDate : DateTime.UtcNow;
        sub.EndDate = sub.BillingPeriod switch
        {
            BillingPeriod.Quarterly => baseDate.AddMonths(3),
            BillingPeriod.Yearly => baseDate.AddYears(1),
            _ => baseDate.AddMonths(1)
        };
        sub.Status = SubscriptionStatus.Active;
        sub.UpdatedBy = actorUserId;

        _db.SubscriptionHistory.Add(new SubscriptionHistory
        {
            SubscriptionId = sub.Id,
            PreviousStatus = prevStatus,
            NewStatus = SubscriptionStatus.Active,
            Action = "Renewed",
            Remarks = $"Payment {refNo} (₱{request.Amount:N2}) extended EndDate to {sub.EndDate:MM-dd-yyyy}."
        });

        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "SubscriptionPayment.Recorded", nameof(Subscription), sub.Id,
            $"Recorded payment {refNo} (₱{request.Amount:N2}); extended EndDate to {sub.EndDate:MM-dd-yyyy}.", ct);
    }

    public async Task SuspendSubscriptionAsync(int subscriptionId, int? actorUserId, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct)
            ?? throw new NotFoundException(nameof(Subscription), subscriptionId);
        var prev = sub.Status;
        sub.Status = SubscriptionStatus.Suspended;
        _db.SubscriptionHistory.Add(new SubscriptionHistory { SubscriptionId = sub.Id, PreviousStatus = prev, NewStatus = SubscriptionStatus.Suspended, Action = "Suspended" });
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "Subscription.Suspended", nameof(Subscription), sub.Id, "Suspended subscription.", ct);
    }

    public async Task ReactivateSubscriptionAsync(int subscriptionId, int? actorUserId, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct)
            ?? throw new NotFoundException(nameof(Subscription), subscriptionId);
        var prev = sub.Status;
        sub.Status = SubscriptionStatus.Active;
        _db.SubscriptionHistory.Add(new SubscriptionHistory { SubscriptionId = sub.Id, PreviousStatus = prev, NewStatus = SubscriptionStatus.Active, Action = "Reactivated" });
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "Subscription.Reactivated", nameof(Subscription), sub.Id, "Reactivated subscription.", ct);
    }

    public async Task SoftDeleteSubscriptionAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException(nameof(Subscription), id);
        sub.IsDeleted = true;
        sub.Status = SubscriptionStatus.Cancelled;
        sub.DeletedAt = DateTime.UtcNow;
        sub.DeletedBy = actorUserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreSubscriptionAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var sub = await _db.Subscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException(nameof(Subscription), id);
        sub.IsDeleted = false;
        sub.Status = SubscriptionStatus.Active;
        sub.DeletedAt = null;
        sub.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    // ─── Terms & Conditions ───────────────────────────────────────
    public async Task<PagedResult<TermsVersionDto>> GetTermsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = includeArchived ? _db.TermsVersions.IgnoreQueryFilters() : _db.TermsVersions.AsQueryable();
        q = q.Include(t => t.Acceptances).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(t => t.VersionNumber.ToLower().Contains(term) || t.Title.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(t => t.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(t => MapTerms(t)).ToListAsync(ct);
        return new PagedResult<TermsVersionDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<TermsVersionDto> CreateTermsDraftAsync(SaveTermsVersionRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var ver = request.VersionNumber.Trim();
        if (await _db.TermsVersions.IgnoreQueryFilters().AnyAsync(t => t.VersionNumber == ver, ct))
            throw new ConflictException($"Terms version '{ver}' already exists.");

        var entity = new TermsVersion
        {
            VersionNumber = ver,
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            EffectiveDate = request.EffectiveDate,
            IsPublished = false,
            CreatedBy = actorUserId
        };

        _db.TermsVersions.Add(entity);
        await _db.SaveChangesAsync(ct);
        return MapTerms(entity);
    }

    public async Task<TermsVersionDto> UpdateTermsDraftAsync(int id, SaveTermsVersionRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var entity = await _db.TermsVersions.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException(nameof(TermsVersion), id);

        if (entity.IsPublished)
            throw new DomainException("Published Terms & Conditions versions are immutable and cannot be edited.");

        entity.VersionNumber = request.VersionNumber.Trim();
        entity.Title = request.Title.Trim();
        entity.Content = request.Content.Trim();
        entity.EffectiveDate = request.EffectiveDate;
        entity.UpdatedBy = actorUserId;

        await _db.SaveChangesAsync(ct);
        return MapTerms(entity);
    }

    public async Task PublishTermsAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var entity = await _db.TermsVersions.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException(nameof(TermsVersion), id);

        if (entity.IsPublished)
            throw new DomainException("This version is already published.");

        // Archive previously published versions
        var previousPublished = await _db.TermsVersions.Where(t => t.IsPublished && !t.IsArchived).ToListAsync(ct);
        foreach (var prev in previousPublished)
        {
            prev.IsArchived = true;
        }

        entity.IsPublished = true;
        entity.PublishedAt = DateTime.UtcNow;
        entity.EffectiveDate ??= DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "Terms.Published", nameof(TermsVersion), id, $"Published Terms version '{entity.VersionNumber}'.", ct);
    }

    public async Task SoftDeleteTermsAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var entity = await _db.TermsVersions.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException(nameof(TermsVersion), id);
        entity.IsDeleted = true;
        entity.IsArchived = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = actorUserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreTermsAsync(int id, int? actorUserId, CancellationToken ct = default)
    {
        var entity = await _db.TermsVersions.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException(nameof(TermsVersion), id);
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    // ─── Platform Settings & Audit Logs ───────────────────────────
    public async Task<PagedResult<PlatformSettingDto>> GetSettingsAsync(string? search, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = _db.PlatformSettings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(s => s.SettingKey.ToLower().Contains(term) || s.Category.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(s => s.Category).ThenBy(s => s.SettingKey).Skip((page - 1) * size).Take(size)
            .Select(s => new PlatformSettingDto { Id = s.Id, SettingKey = s.SettingKey, SettingValue = s.SettingValue, Category = s.Category, Description = s.Description })
            .ToListAsync(ct);
        return new PagedResult<PlatformSettingDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<PlatformSettingDto> UpsertSettingAsync(SavePlatformSettingRequestDto request, int? actorUserId, CancellationToken ct = default)
    {
        var key = request.SettingKey.Trim();
        var entity = await _db.PlatformSettings.FirstOrDefaultAsync(s => s.SettingKey == key, ct);
        if (entity is null)
        {
            entity = new PlatformSetting { SettingKey = key, CreatedBy = actorUserId };
            _db.PlatformSettings.Add(entity);
        }

        entity.SettingValue = request.SettingValue.Trim();
        entity.Category = request.Category.Trim();
        entity.Description = request.Description?.Trim();
        entity.UpdatedBy = actorUserId;

        await _db.SaveChangesAsync(ct);
        await AuditAsync(actorUserId, "PlatformSetting.Saved", nameof(PlatformSetting), entity.Id, $"Updated setting '{key}'.", ct);
        return new PlatformSettingDto { Id = entity.Id, SettingKey = entity.SettingKey, SettingValue = entity.SettingValue, Category = entity.Category, Description = entity.Description };
    }

    public async Task<PagedResult<PlatformAuditLogDto>> GetAuditLogsAsync(string? search, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var q = _db.PlatformAuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(l =>
                l.Action.ToLower().Contains(term) ||
                l.EntityName.ToLower().Contains(term) ||
                (l.ActorEmail != null && l.ActorEmail.ToLower().Contains(term)) ||
                (l.Details != null && l.Details.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(l => l.OccurredAt).Skip((page - 1) * size).Take(size)
            .Select(l => new PlatformAuditLogDto
            {
                Id = l.Id,
                ActorUserId = l.ActorUserId,
                ActorEmail = l.ActorEmail,
                Action = l.Action,
                EntityName = l.EntityName,
                EntityId = l.EntityId,
                Details = l.Details,
                IpAddress = l.IpAddress,
                OccurredAt = l.OccurredAt
            }).ToListAsync(ct);

        return new PagedResult<PlatformAuditLogDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    private async Task AuditAsync(int? actorUserId, string action, string entityName, int entityId, string details, CancellationToken ct)
    {
        _db.PlatformAuditLogs.Add(new PlatformAuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            Details = details,
            OccurredAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }

    private static PlatformUserDto MapUser(PlatformUser u) => new()
    {
        Id = u.Id, FirstName = u.FirstName, LastName = u.LastName, Email = u.Email,
        RoleName = u.RoleName, Status = u.Status.ToString(), LastLoginAt = u.LastLoginAt, IsDeleted = u.IsDeleted
    };

    private static SubscriptionPlanDto MapPlan(SubscriptionPlan p) => new()
    {
        Id = p.Id, Name = p.Name, Code = p.Code, Description = p.Description,
        MonthlyPrice = p.MonthlyPrice, QuarterlyPrice = p.QuarterlyPrice, YearlyPrice = p.YearlyPrice,
        MaxBranches = p.MaxBranches, MaxUsers = p.MaxUsers, IsActive = p.IsActive, IsDeleted = p.IsDeleted
    };

    private static SubscriptionDto MapSub(Subscription s) => new()
    {
        Id = s.Id, TenantId = s.TenantId, CompanyName = s.Tenant?.CompanyName ?? string.Empty,
        SubscriptionPlanId = s.SubscriptionPlanId, PlanName = s.SubscriptionPlan?.Name ?? string.Empty,
        BillingPeriod = s.BillingPeriod.ToString(), Status = s.Status.ToString(),
        StartDate = s.StartDate, EndDate = s.EndDate, PriceAmount = s.PriceAmount,
        AutoRenew = s.AutoRenew, IsDeleted = s.IsDeleted
    };

    private static TermsVersionDto MapTerms(TermsVersion t) => new()
    {
        Id = t.Id, VersionNumber = t.VersionNumber, Title = t.Title, Content = t.Content,
        IsPublished = t.IsPublished, IsArchived = t.IsArchived, EffectiveDate = t.EffectiveDate,
        PublishedAt = t.PublishedAt, AcceptanceCount = t.Acceptances?.Count ?? 0, IsDeleted = t.IsDeleted
    };
}
