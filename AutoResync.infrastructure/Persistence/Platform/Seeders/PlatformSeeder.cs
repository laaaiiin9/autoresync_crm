using AutoResync.domain.Common;
using AutoResync.domain.Entities.Platform;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Platform.Seeders;

/// <summary>
/// Idempotently seeds the initial Super Admin account (with AccountDirectory entry)
/// and baseline SubscriptionPlans into AutoResync_PlatformDB.
/// </summary>
public static class PlatformSeeder
{
    public static async Task SeedAsync(
        PlatformDbContext dbContext,
        IPasswordHasher passwordHasher,
        CancellationToken cancellationToken = default)
    {
        const string defaultAdminEmail = "superadmin@autoresync.local";
        var normalizedEmail = defaultAdminEmail.ToUpperInvariant();

        if (!await dbContext.PlatformUsers.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            var admin = new PlatformUser
            {
                FirstName = "System",
                LastName = "Administrator",
                Email = defaultAdminEmail,
                NormalizedEmail = normalizedEmail,
                PasswordHash = passwordHasher.HashPassword("SuperAdmin@123!"),
                RoleName = SystemRoles.SuperAdmin,
                Status = AccountStatus.Active
            };

            dbContext.PlatformUsers.Add(admin);
            await dbContext.SaveChangesAsync(cancellationToken);

            if (!await dbContext.AccountDirectory.AnyAsync(a => a.NormalizedEmail == normalizedEmail, cancellationToken))
            {
                dbContext.AccountDirectory.Add(new AccountDirectory
                {
                    NormalizedEmail = normalizedEmail,
                    AccountScope = AccountScope.Platform,
                    PlatformUserId = admin.Id,
                    IsActive = true
                });
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        if (!await dbContext.SubscriptionPlans.AnyAsync(cancellationToken))
        {
            dbContext.SubscriptionPlans.AddRange(
                new SubscriptionPlan
                {
                    Name = "Starter",
                    Code = "STARTER",
                    Description = "1 Branch, 5 User Accounts, Basic Reports only, No Loyalty Management, Simple Analytics.",
                    MonthlyPrice = 1499m,
                    QuarterlyPrice = 4199m,
                    YearlyPrice = 14990m,
                    MaxBranches = 1,
                    MaxUsers = 5,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Professional",
                    Code = "PRO",
                    Description = "Up to 3 Branches, 15 User Accounts, Basic Reports only, Loyalty Management, Standard Analytics.",
                    MonthlyPrice = 2999m,
                    QuarterlyPrice = 8499m,
                    YearlyPrice = 29990m,
                    MaxBranches = 3,
                    MaxUsers = 15,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Enterprise",
                    Code = "ENTERPRISE",
                    Description = "Unlimited Branches & Users, Full Reports with CSV/PDF Export, Loyalty Management, Full Analytics.",
                    MonthlyPrice = 5999m,
                    QuarterlyPrice = 16999m,
                    YearlyPrice = 59990m,
                    MaxBranches = 999,
                    MaxUsers = 500,
                    IsActive = true
                });

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Sync legacy default quotas to the updated tier limits cleanly
            var plans = await dbContext.SubscriptionPlans.ToListAsync(cancellationToken);
            var changed = false;
            foreach (var p in plans)
            {
                if (p.Code == "STARTER" && (p.MaxUsers == 10 || p.MaxUsers == 3))
                {
                    p.MaxBranches = 1;
                    p.MaxUsers = 5;
                    p.Description = "1 Branch, 5 User Accounts, Basic Reports only, No Loyalty Management, Simple Analytics.";
                    changed = true;
                }
                else if (p.Code == "PRO" && (p.MaxBranches == 5 || p.MaxUsers == 50))
                {
                    p.MaxBranches = 3;
                    p.MaxUsers = 15;
                    p.Description = "Up to 3 Branches, 15 User Accounts, Basic Reports only, Loyalty Management, Standard Analytics.";
                    changed = true;
                }
                else if (p.Code == "ENTERPRISE" && (p.MaxBranches == 25 || p.MaxUsers == 250))
                {
                    p.MaxBranches = 999;
                    p.MaxUsers = 500;
                    p.Description = "Unlimited Branches & Users, Full Reports with CSV/PDF Export, Loyalty Management, Full Analytics.";
                    changed = true;
                }
            }
            if (changed) await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seed 6 default global Platform Settings idempotently
        var defaultSettings = new[]
        {
            ("General", "SupportEmail", "support@autoresync.local", "Support email displayed in suspended/expired tenant login messages."),
            ("Billing", "SubscriptionGracePeriodDays", "0", "Optional grace days after EndDate before an expired subscription blocks tenant login."),
            ("Billing", "DefaultTrialDays", "14", "Default trial length in days for new trial subscriptions."),
            ("Security", "MaxFailedLoginAttempts", "5", "Number of wrong password tries before temporarily locking an account."),
            ("Security", "LockoutDurationMinutes", "15", "Minutes an account stays locked after exceeding failed login attempts."),
            ("Sync", "SyncIntervalMinutes", "5", "Default background synchronization interval in minutes for Local-First Sync.")
        };

        var addedSetting = false;
        foreach (var (category, key, val, desc) in defaultSettings)
        {
            if (!await dbContext.PlatformSettings.AnyAsync(s => s.SettingKey == key, cancellationToken))
            {
                dbContext.PlatformSettings.Add(new PlatformSetting
                {
                    Category = category,
                    SettingKey = key,
                    SettingValue = val,
                    Description = desc
                });
                addedSetting = true;
            }
        }

        if (addedSetting)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
