using AutoResync.domain.Enums;

namespace AutoResync.domain.Interfaces.Services;

public sealed record TenantRegistrationModel(
    string CompanyName,
    string CompanyCode,
    string BusinessEmail,
    string ContactNumber,
    string Address,
    int SubscriptionPlanId,
    BillingPeriod BillingPeriod,
    string InitialOwnerFirstName,
    string InitialOwnerLastName,
    string InitialOwnerEmail,
    string InitialOwnerPassword,
    int? ActorUserId);

public sealed record TenantProvisioningResult(
    int TenantId,
    string CompanyName,
    string CompanyCode,
    string DatabaseName,
    TenantStatus Status,
    int InitialOwnerUserId,
    string InitialOwnerEmail,
    bool IsProvisioned,
    IReadOnlyList<string> AppliedMigrations);

public interface ITenantProvisioningService
{
    Task<TenantProvisioningResult> RegisterAndProvisionTenantAsync(
        TenantRegistrationModel model,
        CancellationToken cancellationToken = default);

    Task<TenantProvisioningResult> RetryProvisioningAsync(
        int tenantId,
        string initialOwnerFirstName,
        string initialOwnerLastName,
        string initialOwnerEmail,
        string initialOwnerPassword,
        int? actorUserId,
        CancellationToken cancellationToken = default);
}
