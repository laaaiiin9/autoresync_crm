namespace AutoResync.domain.Common;

/// <summary>
/// Canonical permission codes enforced across UI, API authorization policies,
/// application services, and data access.
/// </summary>
public static class Permissions
{
    // Platform (Super Admin)
    public const string PlatformOverviewView = "platform.overview.view";
    public const string TenantsManage = "tenants.manage";
    public const string PlatformUsersManage = "platform_users.manage";
    public const string SubscriptionsManage = "subscriptions.manage";
    public const string TermsManage = "terms.manage";
    public const string PlatformSettingsManage = "platform_settings.manage";
    public const string PlatformAuditLogsView = "platform_audit_logs.view";

    // Customers
    public const string CustomersView = "customers.view";
    public const string CustomersCreate = "customers.create";
    public const string CustomersUpdate = "customers.update";
    public const string CustomersSoftDelete = "customers.soft_delete";
    public const string CustomersRestore = "customers.restore";

    // Vehicles
    public const string VehiclesView = "vehicles.view";
    public const string VehiclesCreate = "vehicles.create";
    public const string VehiclesUpdate = "vehicles.update";
    public const string VehiclesSoftDelete = "vehicles.soft_delete";
    public const string VehiclesRestore = "vehicles.restore";

    // Inquiries
    public const string InquiriesView = "inquiries.view";
    public const string InquiriesCreate = "inquiries.create";
    public const string InquiriesUpdate = "inquiries.update";
    public const string InquiriesSoftDelete = "inquiries.soft_delete";

    // Repair Jobs
    public const string RepairJobsView = "repairjobs.view";
    public const string RepairJobsCreate = "repairjobs.create";
    public const string RepairJobsUpdate = "repairjobs.update";
    public const string RepairJobsAssign = "repairjobs.assign";
    public const string RepairJobsUpdateStatus = "repairjobs.update_status";
    public const string RepairJobsSoftDelete = "repairjobs.soft_delete";

    // Payments
    public const string PaymentsView = "payments.view";
    public const string PaymentsCreate = "payments.create";
    public const string PaymentsVoidOrRefund = "payments.void_or_refund";

    // Equipment
    public const string EquipmentView = "equipment.view";
    public const string EquipmentManage = "equipment.manage";
    public const string EquipmentRequest = "equipment.request";
    public const string EquipmentReturn = "equipment.return";

    // Feedback, Loyalty & Notifications
    public const string FeedbackManage = "feedback.manage";
    public const string LoyaltyManage = "loyalty.manage";
    public const string NotificationsView = "notifications.view";

    // Organization & BI
    public const string BranchesManage = "branches.manage";
    public const string UsersManage = "users.manage";
    public const string ReportsView = "reports.view";
    public const string BusinessIntelligenceView = "businessintelligence.view";

    public static readonly IReadOnlyList<string> SuperAdminPermissions = new[]
    {
        PlatformOverviewView,
        TenantsManage,
        PlatformUsersManage,
        SubscriptionsManage,
        TermsManage,
        PlatformSettingsManage,
        PlatformAuditLogsView
    };
}
