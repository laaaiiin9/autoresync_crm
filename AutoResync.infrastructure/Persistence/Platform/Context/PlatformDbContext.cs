using AutoResync.domain.Entities.Platform;
using TenantEntity = AutoResync.domain.Entities.Platform.Tenant;
using AutoResync.infrastructure.Configurations;
using AutoResync.infrastructure.Persistence.Platform.Configurations.PlatformUsers;
using AutoResync.infrastructure.Persistence.Platform.Configurations.Subscriptions;
using AutoResync.infrastructure.Persistence.Platform.Configurations.Tenants;
using AutoResync.infrastructure.Persistence.Platform.Configurations.Terms;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Platform.Context;

/// <summary>
/// Central platform database context (AutoResync_PlatformDB).
/// Manages tenants, subscriptions, platform users, AccountDirectory, terms, and platform audit logs.
/// </summary>
public class PlatformDbContext : DbContext
{
    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options)
    {
    }

    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();
    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();
    public DbSet<AccountDirectory> AccountDirectory => Set<AccountDirectory>();
    public DbSet<TenantDatabaseConnection> TenantDatabaseConnections => Set<TenantDatabaseConnection>();
    public DbSet<TenantDatabaseEndpoint> TenantDatabaseEndpoints => Set<TenantDatabaseEndpoint>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<SubscriptionHistory> SubscriptionHistory => Set<SubscriptionHistory>();
    public DbSet<TermsVersion> TermsVersions => Set<TermsVersion>();
    public DbSet<TermsAcceptance> TermsAcceptances => Set<TermsAcceptance>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();
    public DbSet<PlatformAuditLog> PlatformAuditLogs => Set<PlatformAuditLog>();
    public DbSet<TenantProvisioningLog> TenantProvisioningLogs => Set<TenantProvisioningLog>();
    public DbSet<TenantSchemaVersion> TenantSchemaVersions => Set<TenantSchemaVersion>();
    public DbSet<TenantInstallation> TenantInstallations => Set<TenantInstallation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new TenantDatabaseConnectionConfiguration());
        modelBuilder.ApplyConfiguration(new TenantDatabaseEndpointConfiguration());
        modelBuilder.ApplyConfiguration(new TenantProvisioningLogConfiguration());
        modelBuilder.ApplyConfiguration(new TenantSchemaVersionConfiguration());
        modelBuilder.ApplyConfiguration(new TenantInstallationConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformUserConfiguration());
        modelBuilder.ApplyConfiguration(new AccountDirectoryConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformSettingConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformAuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new SubscriptionPlanConfiguration());
        modelBuilder.ApplyConfiguration(new SubscriptionConfiguration());
        modelBuilder.ApplyConfiguration(new SubscriptionPaymentConfiguration());
        modelBuilder.ApplyConfiguration(new SubscriptionHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new TermsVersionConfiguration());
        modelBuilder.ApplyConfiguration(new TermsAcceptanceConfiguration());

        modelBuilder.ApplyGlobalConventions();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ChangeTracker.ApplyAuditTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ChangeTracker.ApplyAuditTimestamps();
        return base.SaveChanges();
    }
}
