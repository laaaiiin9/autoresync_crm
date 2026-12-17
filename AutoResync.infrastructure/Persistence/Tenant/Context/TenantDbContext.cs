using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.Equipment;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Entities.Tenant.Retention;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Entities.Tenant.Vehicles;
using AutoResync.infrastructure.Configurations;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Authentication;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Branches;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Customers;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Employees;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Equipment;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Inquiries;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Loyalty;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Payments;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.RepairJobs;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Retention;
using AutoResync.infrastructure.Persistence.Tenant.Configurations.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Tenant.Context;

/// <summary>
/// Per-tenant operational database context (e.g., AutoResync_Tenant_001).
/// Contains all operational automotive repair CRM tables, RBAC tables, and synchronization tables.
/// </summary>
public class TenantDbContext : DbContext
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options) : base(options)
    {
    }

    protected TenantDbContext(DbContextOptions options) : base(options)
    {
    }

    // Authentication & RBAC
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // Core Business
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerInquiry> CustomerInquiries => Set<CustomerInquiry>();
    public DbSet<CustomerFeedback> CustomerFeedback => Set<CustomerFeedback>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    // Repair Operations
    public DbSet<RepairJob> RepairJobs => Set<RepairJob>();
    public DbSet<RepairJobAssignment> RepairJobAssignments => Set<RepairJobAssignment>();
    public DbSet<RepairJobService> RepairJobServices => Set<RepairJobService>();
    public DbSet<RepairApproval> RepairApprovals => Set<RepairApproval>();
    public DbSet<RepairStatusHistory> RepairStatusHistory => Set<RepairStatusHistory>();

    // Financial
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentDetail> PaymentDetails => Set<PaymentDetail>();
    public DbSet<Receipt> Receipts => Set<Receipt>();

    // Equipment
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<EquipmentRequest> EquipmentRequests => Set<EquipmentRequest>();
    public DbSet<EquipmentRequestItem> EquipmentRequestItems => Set<EquipmentRequestItem>();
    public DbSet<EquipmentTransaction> EquipmentTransactions => Set<EquipmentTransaction>();
    public DbSet<EquipmentMaintenance> EquipmentMaintenance => Set<EquipmentMaintenance>();

    // Loyalty, Retention, Notifications & Audit
    public DbSet<LoyaltyProgram> LoyaltyPrograms => Set<LoyaltyProgram>();
    public DbSet<CustomerLoyaltyAccount> CustomerLoyaltyAccounts => Set<CustomerLoyaltyAccount>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    public DbSet<DiscountPromotion> DiscountPromotions => Set<DiscountPromotion>();
    public DbSet<RetentionStrategyDoc> RetentionStrategyDocs => Set<RetentionStrategyDoc>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<TenantAuditLog> TenantAuditLogs => Set<TenantAuditLog>();

    // Synchronization
    public DbSet<SyncOutbox> SyncOutbox => Set<SyncOutbox>();
    public DbSet<SyncInbox> SyncInbox => Set<SyncInbox>();
    public DbSet<SyncConflict> SyncConflicts => Set<SyncConflict>();
    public DbSet<SyncMetadata> SyncMetadata => Set<SyncMetadata>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new PermissionConfiguration());
        modelBuilder.ApplyConfiguration(new UserRoleConfiguration());
        modelBuilder.ApplyConfiguration(new RolePermissionConfiguration());
        modelBuilder.ApplyConfiguration(new UserBranchConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new BranchConfiguration());
        modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerFeedbackConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerInquiryConfiguration());
        modelBuilder.ApplyConfiguration(new VehicleConfiguration());
        modelBuilder.ApplyConfiguration(new RepairJobConfiguration());
        modelBuilder.ApplyConfiguration(new RepairJobAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new RepairJobServiceConfiguration());
        modelBuilder.ApplyConfiguration(new RepairApprovalConfiguration());
        modelBuilder.ApplyConfiguration(new RepairStatusHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentDetailConfiguration());
        modelBuilder.ApplyConfiguration(new ReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new EquipmentConfiguration());
        modelBuilder.ApplyConfiguration(new EquipmentRequestConfiguration());
        modelBuilder.ApplyConfiguration(new EquipmentRequestItemConfiguration());
        modelBuilder.ApplyConfiguration(new EquipmentTransactionConfiguration());
        modelBuilder.ApplyConfiguration(new EquipmentMaintenanceConfiguration());
        modelBuilder.ApplyConfiguration(new LoyaltyProgramConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerLoyaltyAccountConfiguration());
        modelBuilder.ApplyConfiguration(new LoyaltyTransactionConfiguration());
        modelBuilder.ApplyConfiguration(new DiscountPromotionConfiguration());
        modelBuilder.ApplyConfiguration(new RetentionStrategyDocConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
        modelBuilder.ApplyConfiguration(new TenantAuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new SyncOutboxConfiguration());
        modelBuilder.ApplyConfiguration(new SyncInboxConfiguration());
        modelBuilder.ApplyConfiguration(new SyncConflictConfiguration());
        modelBuilder.ApplyConfiguration(new SyncMetadataConfiguration());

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
