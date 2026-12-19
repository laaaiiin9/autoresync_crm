using AutoResync.api.DTOs.Platform.AuditLogs;
using AutoResync.api.DTOs.Platform.PlatformUsers;
using AutoResync.api.DTOs.Platform.Subscriptions;
using AutoResync.api.DTOs.Platform.Terms;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Platform;

public interface IPlatformAdminService
{
    Task<PlatformOverviewDto> GetOverviewAsync(DateTime? startDate = null, DateTime? endDate = null, string? period = null, CancellationToken ct = default);

    // Platform Users
    Task<PagedResult<PlatformUserDto>> GetPlatformUsersAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<PlatformUserDto> CreatePlatformUserAsync(CreatePlatformUserRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<PlatformUserDto> UpdatePlatformUserAsync(int id, UpdatePlatformUserRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task SoftDeletePlatformUserAsync(int id, int? actorUserId, CancellationToken ct = default);
    Task RestorePlatformUserAsync(int id, int? actorUserId, CancellationToken ct = default);

    // Subscription Plans
    Task<PagedResult<SubscriptionPlanDto>> GetPlansAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<SubscriptionPlanDto> CreatePlanAsync(SaveSubscriptionPlanRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<SubscriptionPlanDto> UpdatePlanAsync(int id, SaveSubscriptionPlanRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task SoftDeletePlanAsync(int id, int? actorUserId, CancellationToken ct = default);
    Task RestorePlanAsync(int id, int? actorUserId, CancellationToken ct = default);

    // Subscriptions & Payments
    Task<PagedResult<SubscriptionDto>> GetSubscriptionsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<SubscriptionDto> CreateSubscriptionAsync(CreateSubscriptionRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<SubscriptionDto> ChangeSubscriptionPlanAsync(int subscriptionId, ChangeSubscriptionPlanRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task RecordSubscriptionPaymentAsync(int subscriptionId, RecordSubscriptionPaymentRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<PagedResult<SubscriptionPaymentHistoryDto>> GetSubscriptionPaymentsAsync(string? search, int pageNumber, int pageSize, CancellationToken ct = default);
    Task SuspendSubscriptionAsync(int subscriptionId, int? actorUserId, CancellationToken ct = default);
    Task ReactivateSubscriptionAsync(int subscriptionId, int? actorUserId, CancellationToken ct = default);
    Task SoftDeleteSubscriptionAsync(int id, int? actorUserId, CancellationToken ct = default);
    Task RestoreSubscriptionAsync(int id, int? actorUserId, CancellationToken ct = default);

    // Terms & Conditions
    Task<PagedResult<TermsVersionDto>> GetTermsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<TermsVersionDto> CreateTermsDraftAsync(SaveTermsVersionRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<TermsVersionDto> UpdateTermsDraftAsync(int id, SaveTermsVersionRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task PublishTermsAsync(int id, int? actorUserId, CancellationToken ct = default);
    Task SoftDeleteTermsAsync(int id, int? actorUserId, CancellationToken ct = default);
    Task RestoreTermsAsync(int id, int? actorUserId, CancellationToken ct = default);

    // Platform Settings & Audit Logs
    Task<PagedResult<PlatformSettingDto>> GetSettingsAsync(string? search, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<PlatformSettingDto> UpsertSettingAsync(SavePlatformSettingRequestDto request, int? actorUserId, CancellationToken ct = default);
    Task<PagedResult<PlatformAuditLogDto>> GetAuditLogsAsync(string? search, int pageNumber, int pageSize, CancellationToken ct = default);
}
