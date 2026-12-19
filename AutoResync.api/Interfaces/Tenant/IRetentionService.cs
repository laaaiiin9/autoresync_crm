using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.DTOs.Tenant.Retention;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Tenant;

public interface IRetentionService
{
    Task<PagedResult<DiscountPromotionDto>> GetDiscountsAsync(string? search, string? discountType, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<DiscountPromotionDto> CreateDiscountAsync(SaveDiscountPromotionRequestDto request, CancellationToken ct = default);
    Task<DiscountPromotionDto> UpdateDiscountAsync(int id, SaveDiscountPromotionRequestDto request, CancellationToken ct = default);
    Task<DiscountPromotionDto> ReviewDiscountAsync(int id, ReviewProposalRequestDto request, CancellationToken ct = default);
    Task SoftDeleteDiscountAsync(int id, CancellationToken ct = default);
    Task RestoreDiscountAsync(int id, CancellationToken ct = default);
    Task<JobDiscountEligibilityResponseDto> GetEligibleDiscountsForJobAsync(int repairJobId, CancellationToken ct = default);
    Task<ApplyDiscountResponseDto> ApplyDiscountToRepairJobAsync(int discountId, ApplyDiscountRequestDto request, CancellationToken ct = default);
    Task<EmailCampaignResultDto> NotifyEligibleCustomersForDiscountAsync(int discountId, CancellationToken ct = default);
    Task<EmailCampaignResultDto> SendWinBackEmailsAsync(CancellationToken ct = default);
    Task<RetentionBiSnapshotDto> GetBiSnapshotAsync(CancellationToken ct = default);

    Task<PagedResult<RetentionStrategyDocDto>> GetDocsAsync(string? search, string? strategyType, string? status, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<RetentionStrategyDocDto> CreateDocAsync(SaveRetentionStrategyDocRequestDto request, CancellationToken ct = default);
    Task<RetentionStrategyDocDto> UpdateDocAsync(int id, SaveRetentionStrategyDocRequestDto request, CancellationToken ct = default);
    Task SoftDeleteDocAsync(int id, CancellationToken ct = default);
    Task RestoreDocAsync(int id, CancellationToken ct = default);

    Task<PagedResult<RetentionLogEntryDto>> GetLogsAsync(string? search, string? actionFilter, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<RetentionLogEntryDto> AddLogNoteAsync(CreateRetentionLogNoteRequestDto request, CancellationToken ct = default);
}
