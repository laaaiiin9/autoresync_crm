using System;

namespace AutoResync.Models.Tenants
{
    public sealed class TenantListItemDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyCode { get; set; } = string.Empty;
        public string BusinessEmail { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsDatabaseProvisioned { get; set; }
        public string CurrentPlanName { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ProvisionedDisplay => IsDatabaseProvisioned ? "Provisioned" : "Pending";
    }

    public sealed class TenantDetailDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyCode { get; set; } = string.Empty;
        public string BusinessEmail { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsDatabaseProvisioned { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class RegisterTenantRequestDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyCode { get; set; }
        public string BusinessEmail { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int SubscriptionPlanId { get; set; }
        public int BillingPeriod { get; set; }
        public string InitialOwnerFirstName { get; set; } = string.Empty;
        public string InitialOwnerLastName { get; set; } = string.Empty;
        public string InitialOwnerEmail { get; set; } = string.Empty;
        public string InitialOwnerPassword { get; set; } = string.Empty;
    }

    public sealed class UpdateTenantRequestDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string BusinessEmail { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    public sealed class TenantProvisioningResponseDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyCode { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsProvisioned { get; set; }
        public string InitialOwnerEmail { get; set; } = string.Empty;
        public int AppliedMigrationsCount { get; set; }
    }

    public sealed class OwnerAccountInfoDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int OwnerUserId { get; set; }
        public string OwnerFullName { get; set; } = string.Empty;
        public string CurrentEmail { get; set; } = string.Empty;
        public bool IsLockedOut { get; set; }
    }

    public sealed class RecoverOwnerAccountRequestDto
    {
        public string NewEmail { get; set; }
        public string NewPassword { get; set; }
    }
}
