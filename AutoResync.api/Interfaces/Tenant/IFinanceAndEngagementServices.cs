using AutoResync.api.DTOs.Tenant.Feedback;
using AutoResync.api.DTOs.Tenant.Loyalty;
using AutoResync.api.DTOs.Tenant.Notifications;
using AutoResync.api.DTOs.Tenant.Payments;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Tenant;

public interface IPaymentService
{
    Task<PagedResult<PaymentDto>> GetAllAsync(PaymentQueryDto query, CancellationToken ct = default);
    Task<PaymentDto> RecordPaymentAsync(RecordPaymentRequestDto request, CancellationToken ct = default);
    Task VoidPaymentAsync(int id, string reason, CancellationToken ct = default);
    Task RefundPaymentAsync(int id, string reason, CancellationToken ct = default);
    Task<PagedResult<SalesHistoryItemDto>> GetSalesHistoryAsync(string? search, int? branchId, int pageNumber, int pageSize, CancellationToken ct = default);
}

public interface IFeedbackService
{
    Task<PagedResult<FeedbackDto>> GetAllAsync(string? search, bool? isComplaint, int? branchId, int? rating, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<FeedbackDto> CreateAsync(SaveFeedbackRequestDto request, CancellationToken ct = default);
    Task<FeedbackDto> UpdateAsync(int id, SaveFeedbackRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
}

public interface ILoyaltyService
{
    Task<PagedResult<LoyaltyProgramDto>> GetProgramsAsync(string? search, bool includeArchived, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerLoyaltyBalanceDto>> GetCustomerBalancesAsync(int? loyaltyProgramId, string? search, CancellationToken ct = default);
    Task<LoyaltyProgramDto> CreateProgramAsync(SaveLoyaltyProgramRequestDto request, CancellationToken ct = default);
    Task<LoyaltyProgramDto> UpdateProgramAsync(int id, SaveLoyaltyProgramRequestDto request, CancellationToken ct = default);
    Task<LoyaltyProgramDto> ReviewProgramAsync(int id, ReviewProposalRequestDto request, CancellationToken ct = default);
    Task SoftDeleteProgramAsync(int id, CancellationToken ct = default);
    Task RestoreProgramAsync(int id, CancellationToken ct = default);
    Task<int> AwardPointsAsync(LoyaltyPointsActionDto request, CancellationToken ct = default);
    Task<int> RedeemPointsAsync(LoyaltyPointsActionDto request, CancellationToken ct = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task MarkAsReadAsync(int id, CancellationToken ct = default);
}
