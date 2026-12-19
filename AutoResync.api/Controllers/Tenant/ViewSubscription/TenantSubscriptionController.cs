using AutoResync.domain.Common;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Controllers.Tenant.Subscription;

public sealed class TenantSubscriptionPaymentItemDto
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
}

public sealed class TenantSubscriptionInfoDto
{
    public string CompanyName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string PlanCode { get; set; } = string.Empty;
    public string PlanDescription { get; set; } = string.Empty;
    public string BillingPeriod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal PriceAmount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DaysRemaining { get; set; }
    public int ActiveBranches { get; set; }
    public int MaxBranches { get; set; }
    public int ActiveUsers { get; set; }
    public int MaxUsers { get; set; }
    public List<string> IncludedFeatures { get; set; } = new();
    public List<TenantSubscriptionPaymentItemDto> RecentPayments { get; set; } = new();
}

[ApiController]
[Route("api/tenant/subscription")]
[Authorize]
public sealed class TenantSubscriptionController : ControllerBase
{
    private readonly PlatformDbContext _platformDb;
    private readonly TenantDbContext _tenantDb;
    private readonly ITenantContext _ctx;

    public TenantSubscriptionController(
        PlatformDbContext platformDb,
        TenantDbContext tenantDb,
        ITenantContext ctx)
    {
        _platformDb = platformDb;
        _tenantDb = tenantDb;
        _ctx = ctx;
    }

    [HttpGet]
    public async Task<ActionResult<TenantSubscriptionInfoDto>> GetMySubscription(CancellationToken ct = default)
    {
        if (!_ctx.TenantId.HasValue || !_ctx.UserId.HasValue)
            return Forbid();

        bool isOwner = await _tenantDb.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _ctx.UserId.Value && ur.Role.Name == SystemRoles.Owner, ct);
        if (!isOwner)
            return Forbid();

        var tenant = await _platformDb.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == _ctx.TenantId.Value, ct);

        var sub = await _platformDb.Subscriptions
            .Include(s => s.SubscriptionPlan)
            .Include(s => s.Payments)
            .AsNoTracking()
            .Where(s => s.TenantId == _ctx.TenantId.Value && !s.IsDeleted)
            .OrderByDescending(s => s.EndDate)
            .ThenByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct);

        int activeBranches = await _tenantDb.Branches.AsNoTracking().CountAsync(b => !b.IsDeleted && b.IsActive, ct);
        int activeUsers = await _tenantDb.Users.AsNoTracking().CountAsync(u => !u.IsDeleted && u.Status == AccountStatus.Active, ct);

        var planCode = sub?.SubscriptionPlan?.Code?.Trim().ToUpperInvariant() ?? "STARTER";
        var planName = sub?.SubscriptionPlan?.Name ?? "Starter";
        int maxBranches = sub?.SubscriptionPlan?.MaxBranches ?? 1;
        int maxUsers = sub?.SubscriptionPlan?.MaxUsers ?? 3;

        var features = BuildFeatureList(planCode, planName, maxBranches, maxUsers);
        int daysRemaining = sub != null ? Math.Max(0, (int)Math.Ceiling((sub.EndDate.Date - DateTime.UtcNow.Date).TotalDays)) : 0;

        var payments = sub?.Payments?
            .OrderByDescending(p => p.PaidAt)
            .Take(20)
            .Select(p => new TenantSubscriptionPaymentItemDto
            {
                ReferenceNumber = p.ReferenceNumber,
                Amount = p.Amount,
                PaymentMethod = p.PaymentMethod.ToString(),
                Status = p.Status.ToString(),
                PaidAt = p.PaidAt
            })
            .ToList() ?? new List<TenantSubscriptionPaymentItemDto>();

        return Ok(new TenantSubscriptionInfoDto
        {
            CompanyName = tenant?.CompanyName ?? string.Empty,
            PlanName = planName,
            PlanCode = planCode,
            PlanDescription = sub?.SubscriptionPlan?.Description ?? string.Empty,
            BillingPeriod = sub?.BillingPeriod.ToString() ?? "Monthly",
            Status = sub?.Status.ToString() ?? "Active",
            PriceAmount = sub?.PriceAmount ?? 0m,
            StartDate = sub?.StartDate ?? DateTime.UtcNow,
            EndDate = sub?.EndDate ?? DateTime.UtcNow,
            DaysRemaining = daysRemaining,
            ActiveBranches = activeBranches,
            MaxBranches = maxBranches,
            ActiveUsers = activeUsers,
            MaxUsers = maxUsers,
            IncludedFeatures = features,
            RecentPayments = payments
        });
    }

    private static List<string> BuildFeatureList(string code, string name, int maxBranches, int maxUsers)
    {
        if (code == "ENTERPRISE" || name.Contains("Enterprise", StringComparison.OrdinalIgnoreCase))
        {
            return new List<string>
            {
                "Unlimited Branches",
                "Unlimited User Accounts",
                "Full Reports with CSV & PDF Export",
                "Loyalty & Retention Management (Auto-Points & Promotions)",
                "Full Executive Analytics (All 6 BI Charts)",
                "Core CRM, Repair Jobs, Equipment, Payments & Audit Logs"
            };
        }
        if (code == "PRO" || name.Contains("Professional", StringComparison.OrdinalIgnoreCase))
        {
            return new List<string>
            {
                $"Up to {maxBranches} Branches",
                $"Up to {maxUsers} User Accounts",
                "Basic Reports Only (View in-app)",
                "Loyalty & Retention Management (Auto-Points & Promotions)",
                "Standard Analytics (4 BI Charts + Multi-Branch Filter)",
                "Core CRM, Repair Jobs, Equipment, Payments & Audit Logs"
            };
        }
        return new List<string>
        {
            $"{maxBranches} Branch Only",
            $"Up to {maxUsers} User Accounts",
            "Basic Reports Only (View in-app)",
            "No Loyalty / Retention Management",
            "Simple Analytics (Core KPIs & 2 Overview Charts)",
            "Core CRM, Repair Jobs, Equipment, Payments & Audit Logs"
        };
    }
}
