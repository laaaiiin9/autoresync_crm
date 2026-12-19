using System;

namespace AutoResync.DTOs.Platform
{
    public sealed class TenantListItemDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string CompanyCode { get; set; }
        public string BusinessEmail { get; set; }
        public string ContactNumber { get; set; }
        public string Status { get; set; }
        public bool IsDatabaseProvisioned { get; set; }
        public string CurrentSchemaVersion { get; set; }
        public string CurrentPlanName { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }

        public string ProvisionedDisplay
        {
            get { return IsDatabaseProvisioned ? "Provisioned" : "Pending"; }
        }
    }

    public sealed class TenantDetailDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string CompanyCode { get; set; }
        public string BusinessEmail { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public bool IsDatabaseProvisioned { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class RegisterTenantRequestDto
    {
        public string CompanyName { get; set; }
        public string CompanyCode { get; set; }
        public string BusinessEmail { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public int SubscriptionPlanId { get; set; }
        public int BillingPeriod { get; set; }
        public string InitialOwnerFirstName { get; set; }
        public string InitialOwnerLastName { get; set; }
        public string InitialOwnerEmail { get; set; }
        public string InitialOwnerPassword { get; set; }
    }

    public sealed class UpdateTenantRequestDto
    {
        public string CompanyName { get; set; }
        public string BusinessEmail { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
    }

    public sealed class TenantProvisioningResponseDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; }
        public string CompanyCode { get; set; }
        public string Status { get; set; }
        public bool IsProvisioned { get; set; }
        public string InitialOwnerEmail { get; set; }
        public int AppliedMigrationsCount { get; set; }
    }
}
