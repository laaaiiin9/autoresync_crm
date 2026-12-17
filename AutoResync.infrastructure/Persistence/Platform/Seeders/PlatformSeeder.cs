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
                    Description = "Single-branch automotive repair shop essentials.",
                    MonthlyPrice = 1499m,
                    QuarterlyPrice = 4199m,
                    YearlyPrice = 14990m,
                    MaxBranches = 1,
                    MaxUsers = 10,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Professional",
                    Code = "PRO",
                    Description = "Multi-branch operations with full Business Intelligence and loyalty.",
                    MonthlyPrice = 2999m,
                    QuarterlyPrice = 8499m,
                    YearlyPrice = 29990m,
                    MaxBranches = 5,
                    MaxUsers = 50,
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    Name = "Enterprise",
                    Code = "ENTERPRISE",
                    Description = "High-volume repair shop networks with dedicated support.",
                    MonthlyPrice = 5999m,
                    QuarterlyPrice = 16999m,
                    YearlyPrice = 59990m,
                    MaxBranches = 25,
                    MaxUsers = 250,
                    IsActive = true
                });

            await dbContext.SaveChangesAsync(cancellationToken);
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
