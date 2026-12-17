using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Tenant.Seeders;

/// <summary>
/// Idempotently seeds the standard tenant RBAC roles (Owner, Manager, Receptionist, Mechanic),
/// permissions, and role-permission mappings into a tenant database.
/// </summary>
public static class TenantRbacSeeder
{
    private static readonly (string Code, string Module)[] AllTenantPermissions =
    {
        (Permissions.CustomersView, "Customers"),
        (Permissions.CustomersCreate, "Customers"),
        (Permissions.CustomersUpdate, "Customers"),
        (Permissions.CustomersSoftDelete, "Customers"),
        (Permissions.CustomersRestore, "Customers"),
        (Permissions.VehiclesView, "Vehicles"),
        (Permissions.VehiclesCreate, "Vehicles"),
        (Permissions.VehiclesUpdate, "Vehicles"),
        (Permissions.VehiclesSoftDelete, "Vehicles"),
        (Permissions.VehiclesRestore, "Vehicles"),
        (Permissions.InquiriesView, "Inquiries"),
        (Permissions.InquiriesCreate, "Inquiries"),
        (Permissions.InquiriesUpdate, "Inquiries"),
        (Permissions.InquiriesSoftDelete, "Inquiries"),
        (Permissions.RepairJobsView, "RepairJobs"),
        (Permissions.RepairJobsCreate, "RepairJobs"),
        (Permissions.RepairJobsUpdate, "RepairJobs"),
        (Permissions.RepairJobsAssign, "RepairJobs"),
        (Permissions.RepairJobsUpdateStatus, "RepairJobs"),
        (Permissions.RepairJobsSoftDelete, "RepairJobs"),
        (Permissions.PaymentsView, "Payments"),
        (Permissions.PaymentsCreate, "Payments"),
        (Permissions.PaymentsVoidOrRefund, "Payments"),
        (Permissions.EquipmentView, "Equipment"),
        (Permissions.EquipmentManage, "Equipment"),
        (Permissions.EquipmentRequest, "Equipment"),
        (Permissions.EquipmentReturn, "Equipment"),
        (Permissions.FeedbackManage, "Feedback"),
        (Permissions.LoyaltyManage, "Loyalty"),
        (Permissions.NotificationsView, "Notifications"),
        (Permissions.BranchesManage, "Branches"),
        (Permissions.UsersManage, "Employees"),
        (Permissions.ReportsView, "Reports"),
        (Permissions.BusinessIntelligenceView, "BusinessIntelligence")
    };

    public static async Task SeedAsync(TenantDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var existingPermCodes = await dbContext.Permissions
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        foreach (var (code, module) in AllTenantPermissions)
        {
            if (!existingPermCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            {
                dbContext.Permissions.Add(new Permission
                {
                    Code = code,
                    Module = module,
                    Description = $"Allows {code}"
                });
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        var roleDefinitions = new Dictionary<string, string[]>
        {
            [SystemRoles.Owner] = AllTenantPermissions.Select(p => p.Code).ToArray(),
            [SystemRoles.Manager] = AllTenantPermissions
                .Where(p => p.Code != Permissions.BranchesManage)
                .Select(p => p.Code)
                .ToArray(),
            [SystemRoles.Receptionist] = new[]
            {
                Permissions.CustomersView, Permissions.CustomersCreate, Permissions.CustomersUpdate,
                Permissions.VehiclesView, Permissions.VehiclesCreate, Permissions.VehiclesUpdate,
                Permissions.InquiriesView, Permissions.InquiriesCreate, Permissions.InquiriesUpdate,
                Permissions.RepairJobsView, Permissions.RepairJobsCreate, Permissions.RepairJobsUpdate, Permissions.RepairJobsAssign,
                Permissions.PaymentsView, Permissions.PaymentsCreate,
                Permissions.NotificationsView
            },
            [SystemRoles.Mechanic] = new[]
            {
                Permissions.RepairJobsView, Permissions.RepairJobsUpdateStatus,
                Permissions.EquipmentView, Permissions.EquipmentRequest, Permissions.EquipmentReturn,
                Permissions.NotificationsView
            }
        };

        var permissionsByCode = await dbContext.Permissions
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var (roleName, permCodes) in roleDefinitions)
        {
            var role = await dbContext.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Name == roleName, cancellationToken);

            if (role is null)
            {
                role = new Role
                {
                    Name = roleName,
                    Description = $"Default {roleName} system role",
                    IsSystemRole = true
                };
                dbContext.Roles.Add(role);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            foreach (var code in permCodes)
            {
                if (permissionsByCode.TryGetValue(code, out var perm)
                    && !role.RolePermissions.Any(rp => rp.PermissionId == perm.Id))
                {
                    dbContext.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = perm.Id
                    });
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
