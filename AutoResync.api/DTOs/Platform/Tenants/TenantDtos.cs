using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Platform.Tenants;

public sealed class RegisterTenantRequestDto
{
    [Required, MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? CompanyCode { get; set; }

    [Required, EmailAddress, MaxLength(256)]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public int SubscriptionPlanId { get; set; }

    [Required]
    public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;

    [Required, MaxLength(100)]
    public string InitialOwnerFirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string InitialOwnerLastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string InitialOwnerEmail { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string InitialOwnerPassword { get; set; } = string.Empty;
}

public sealed class RetryProvisioningRequestDto
{
    [Required, MaxLength(100)]
    public string InitialOwnerFirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string InitialOwnerLastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string InitialOwnerEmail { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string InitialOwnerPassword { get; set; } = string.Empty;
}

public sealed class UpdateTenantRequestDto
{
    [Required, MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string BusinessEmail { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Address { get; set; } = string.Empty;
}

public sealed class SuspendTenantRequestDto
{
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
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
    [EmailAddress, MaxLength(256)]
    public string? NewEmail { get; set; }

    [MinLength(8), MaxLength(100)]
    public string? NewPassword { get; set; }
}

public sealed class TenantQueryDto
{
    public string? Search { get; set; }
    public TenantStatus? Status { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class TenantListItemDto
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyCode { get; set; } = string.Empty;
    public string BusinessEmail { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsDatabaseProvisioned { get; set; }
    public string? CurrentSchemaVersion { get; set; }
    public string? CurrentPlanName { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class TenantProvisioningLogDto
{
    public int Id { get; set; }
    public string StepName { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public DateTime ExecutedAt { get; set; }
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
    public DateTime? ActivatedAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public string? SuspensionReason { get; set; }
    public bool IsDatabaseProvisioned { get; set; }
    public DateTime? ProvisionedAt { get; set; }
    public string? CurrentSchemaVersion { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<TenantProvisioningLogDto> ProvisioningLogs { get; set; } = Array.Empty<TenantProvisioningLogDto>();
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

public sealed class TenantMigrationExecutionResponseDto
{
    public int TenantId { get; set; }
    public IReadOnlyList<string> AppliedMigrations { get; set; } = Array.Empty<string>();
    public DateTime ExecutedAtUtc { get; set; }
}

public sealed class RegisterInstallationRequestDto
{
    [Required, MaxLength(150)]
    public string InstallationId { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string DeviceName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string AgentVersion { get; set; } = string.Empty;
}

public sealed class ConfigureTenantCloudDatabaseRequestDto
{
    [Required, MaxLength(2000)]
    public string ConnectionString { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string DatabaseName { get; set; } = string.Empty;
}

public sealed class TenantCloudDatabaseConfigDto
{
    public int TenantId { get; set; }
    public bool IsConfigured { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public string ServerHost { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public bool IsProvisioned { get; set; }
    public string? CurrentSchemaVersion { get; set; }
    public DateTime? ProvisionedAt { get; set; }
}

public sealed class InstallationDto
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string InstallationId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string AgentVersion { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? LastSeenAtUtc { get; set; }
    public DateTime? LastSyncAtUtc { get; set; }
    public string? LocalSchemaVersion { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class InstallationHeartbeatRequestDto
{
    [Required, MaxLength(150)]
    public string InstallationId { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string AgentVersion { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? LocalSchemaVersion { get; set; }

    public DateTime? LastSyncAtUtc { get; set; }
}
