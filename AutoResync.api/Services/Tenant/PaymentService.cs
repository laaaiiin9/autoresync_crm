using AutoResync.api.DTOs.Tenant.Payments;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.api.Services.Notifications;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class PaymentService : IPaymentService
{
    private readonly TenantDbContext _db;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _tenantContext;
    private readonly IEmailService _emailService;

    public PaymentService(TenantDbContext db, PlatformDbContext platformDb, ITenantContext tenantContext, IEmailService emailService)
    {
        _db = db;
        _platformDb = platformDb;
        _tenantContext = tenantContext;
        _emailService = emailService;
    }

    private static bool IsActivePaymentStatus(PaymentStatus status)
        => status == PaymentStatus.Completed || status == PaymentStatus.Partial;

    public async Task<PagedResult<PaymentDto>> GetAllAsync(PaymentQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = _db.Payments
            .Include(p => p.Branch)
            .Include(p => p.Customer)
            .Include(p => p.RepairJob)
            .Include(p => p.Receipt)
            .AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(p => _tenantContext.AuthorizedBranchIds.Contains(p.BranchId));
        if (query.BranchId.HasValue) q = q.Where(p => p.BranchId == query.BranchId.Value);
        if (query.Method.HasValue) q = q.Where(p => p.PaymentMethod == query.Method.Value);
        if (query.Status.HasValue) q = q.Where(p => p.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(p =>
                p.ReferenceNumber.ToLower().Contains(term) ||
                (p.Receipt != null && p.Receipt.ReceiptNumber.ToLower().Contains(term)) ||
                p.RepairJob.JobNumber.ToLower().Contains(term) ||
                (p.Customer.FirstName + " " + p.Customer.LastName).ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(p => p.PaidAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);

        var jobIds = rows.Select(p => p.RepairJobId).Distinct().ToList();
        var paidByJob = await _db.Payments.AsNoTracking()
            .Where(p => jobIds.Contains(p.RepairJobId) && (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial))
            .GroupBy(p => p.RepairJobId)
            .Select(g => new { JobId = g.Key, Paid = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.JobId, x => x.Paid, ct);

        var items = rows.Select(p =>
        {
            var totalPaid = paidByJob.TryGetValue(p.RepairJobId, out var paid) ? paid : 0m;
            var remaining = Math.Max(0m, (p.RepairJob?.TotalCost ?? 0m) - totalPaid);
            return Map(p, remaining);
        }).ToList();

        return new PagedResult<PaymentDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<PagedResult<SalesHistoryItemDto>> GetSalesHistoryAsync(
        string? search,
        int? branchId,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);

        var q = _db.Payments
            .Include(p => p.Branch)
            .Include(p => p.Customer)
            .Include(p => p.RepairJob)
            .Include(p => p.Receipt)
            .AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(p => _tenantContext.AuthorizedBranchIds.Contains(p.BranchId));
        if (branchId.HasValue) q = q.Where(p => p.BranchId == branchId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(p =>
                p.ReferenceNumber.ToLower().Contains(term) ||
                (p.Receipt != null && p.Receipt.ReceiptNumber.ToLower().Contains(term)) ||
                p.RepairJob.JobNumber.ToLower().Contains(term) ||
                (p.Customer.FirstName + " " + p.Customer.LastName).ToLower().Contains(term));
        }

        var payments = await q.ToListAsync(ct);
        var events = new List<SalesHistoryItemDto>();

        foreach (var p in payments)
        {
            var customerName = p.Customer != null ? $"{p.Customer.FirstName} {p.Customer.LastName}".Trim() : string.Empty;
            var jobNumber = p.RepairJob?.JobNumber ?? string.Empty;
            var branchName = p.Branch?.Name ?? string.Empty;

            // Payment recorded event
            events.Add(new SalesHistoryItemDto
            {
                PaymentId = p.Id,
                ReferenceNumber = p.ReferenceNumber,
                ReceiptNumber = p.Receipt?.ReceiptNumber,
                JobNumber = jobNumber,
                CustomerName = customerName,
                BranchName = branchName,
                EventType = p.Status == PaymentStatus.Partial ? "Partial Payment Added" : "Payment Added",
                Amount = p.Amount,
                PaymentMethod = p.PaymentMethod.ToString(),
                EventDate = p.PaidAt,
                Details = string.IsNullOrWhiteSpace(p.Notes) ? "Payment recorded" : p.Notes
            });

            // Voided or Refunded event
            if (p.Status == PaymentStatus.Voided || p.Status == PaymentStatus.Refunded)
            {
                events.Add(new SalesHistoryItemDto
                {
                    PaymentId = p.Id,
                    ReferenceNumber = p.ReferenceNumber,
                    ReceiptNumber = p.Receipt?.ReceiptNumber,
                    JobNumber = jobNumber,
                    CustomerName = customerName,
                    BranchName = branchName,
                    EventType = p.Status == PaymentStatus.Voided ? "Payment Voided" : "Payment Refunded",
                    Amount = -p.Amount,
                    PaymentMethod = p.PaymentMethod.ToString(),
                    EventDate = p.VoidedOrRefundedAt ?? p.UpdatedAt ?? p.PaidAt,
                    Details = string.IsNullOrWhiteSpace(p.VoidOrRefundReason) ? p.Status.ToString() : p.VoidOrRefundReason
                });
            }
        }

        var ordered = events.OrderByDescending(e => e.EventDate).ThenByDescending(e => e.PaymentId).ToList();
        var total = ordered.Count;
        var paged = ordered.Skip((page - 1) * size).Take(size).ToList();

        return new PagedResult<SalesHistoryItemDto>
        {
            Items = paged,
            TotalCount = total,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<PaymentDto> RecordPaymentAsync(RecordPaymentRequestDto request, CancellationToken ct = default)
    {
        var repairJob = await _db.RepairJobs
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.RepairJobId, ct)
            ?? throw new NotFoundException("RepairJob", request.RepairJobId);

        if (repairJob.Status == RepairJobStatus.Cancelled)
        {
            throw new DomainException("Cannot record a payment for a cancelled repair job.");
        }

        var alreadyPaid = repairJob.Payments
            .Where(p => IsActivePaymentStatus(p.Status))
            .Sum(p => p.Amount);

        var remainingBalance = repairJob.TotalCost - alreadyPaid;
        if (remainingBalance <= 0)
        {
            throw new DomainException($"Repair job {repairJob.JobNumber} is already fully paid.");
        }

        if (request.Amount > remainingBalance)
        {
            throw new DomainException(
                $"Payment amount (₱{request.Amount:N2}) exceeds the remaining balance of ₱{remainingBalance:N2} for repair job {repairJob.JobNumber}.");
        }

        var newRemaining = Math.Max(0m, remainingBalance - request.Amount);
        var paymentStatus = newRemaining > 0m ? PaymentStatus.Partial : PaymentStatus.Completed;

        var refNo = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var receiptNo = $"RCP-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        var payment = new Payment
        {
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            RepairJobId = request.RepairJobId,
            ReferenceNumber = refNo,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Status = paymentStatus,
            PaidAt = DateTime.UtcNow,
            Notes = request.Notes?.Trim(),
            CreatedBy = _tenantContext.UserId
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        var receipt = new Receipt
        {
            PaymentId = payment.Id,
            ReceiptNumber = receiptNo,
            IssuedAt = DateTime.UtcNow,
            TotalAmount = payment.Amount,
            CreatedBy = _tenantContext.UserId
        };
        _db.Receipts.Add(receipt);

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = payment.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = paymentStatus == PaymentStatus.Partial ? "Payment.PartialRecorded" : "Payment.Recorded",
            EntityName = nameof(Payment),
            EntityId = payment.Id.ToString(),
            Details = $"Recorded {paymentStatus} payment {refNo} (Receipt {receiptNo}) for ₱{payment.Amount:N2}. Remaining: ₱{newRemaining:N2}."
        });

        // Auto-award loyalty points when an active, Owner-approved Loyalty Program is running
        await TryAutoAwardLoyaltyPointsAsync(payment, repairJob.JobNumber, ct);

        await _db.SaveChangesAsync(ct);

        var loaded = await _db.Payments.Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob).Include(p => p.Receipt)
            .AsNoTracking().FirstAsync(p => p.Id == payment.Id, ct);
        return Map(loaded, newRemaining);
    }

    private async Task TryAutoAwardLoyaltyPointsAsync(Payment payment, string jobNumber, CancellationToken ct)
    {
        // Starter plan does not include Retention / Loyalty
        if (_tenantContext.TenantId.HasValue)
        {
            var latestSub = await _platformDb.Subscriptions
                .Include(s => s.SubscriptionPlan)
                .AsNoTracking()
                .Where(s => s.TenantId == _tenantContext.TenantId.Value && !s.IsDeleted)
                .OrderByDescending(s => s.EndDate)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync(ct);

            var planCode = latestSub?.SubscriptionPlan?.Code?.Trim().ToUpperInvariant() ?? "STARTER";
            var planName = latestSub?.SubscriptionPlan?.Name?.Trim() ?? string.Empty;
            if (planCode == "STARTER" || planName.Contains("Starter", StringComparison.OrdinalIgnoreCase))
                return;
        }

        var today = DateTime.UtcNow.Date;
        var activeProgram = await _db.LoyaltyPrograms
            .AsNoTracking()
            .Where(p => !p.IsDeleted
                && p.IsActive
                && p.ApprovalStatus == "Approved"
                && p.ValidFrom <= today
                && (!p.ValidUntil.HasValue || p.ValidUntil.Value >= today)
                && p.PointsPerCurrencyUnit > 0)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (activeProgram == null) return;

        int earnedPoints = (int)Math.Floor(payment.Amount * activeProgram.PointsPerCurrencyUnit);
        if (earnedPoints <= 0) return;

        var account = await _db.CustomerLoyaltyAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == payment.CustomerId && a.LoyaltyProgramId == activeProgram.Id, ct);

        if (account == null)
        {
            account = new CustomerLoyaltyAccount
            {
                CustomerId = payment.CustomerId,
                LoyaltyProgramId = activeProgram.Id,
                PointsBalance = 0,
                LifetimePointsEarned = 0,
                LifetimePointsRedeemed = 0,
                CreatedBy = _tenantContext.UserId
            };
            _db.CustomerLoyaltyAccounts.Add(account);
            await _db.SaveChangesAsync(ct);
        }

        account.PointsBalance += earnedPoints;
        account.LifetimePointsEarned += earnedPoints;
        account.UpdatedBy = _tenantContext.UserId;

        _db.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerLoyaltyAccountId = account.Id,
            TransactionType = "Earned",
            Points = earnedPoints,
            PaymentId = payment.Id,
            Remarks = $"Auto-earned from payment {payment.ReferenceNumber} ({jobNumber})",
            OccurredAt = DateTime.UtcNow,
            CreatedBy = _tenantContext.UserId
        });

        // Automatically email the customer their newly earned loyalty points & updated balance
        var customer = await _db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == payment.CustomerId, ct);
        if (customer != null && !string.IsNullOrWhiteSpace(customer.Email))
        {
            var customerName = $"{customer.FirstName} {customer.LastName}".Trim();
            var subject = $"You earned {earnedPoints} loyalty points! ({activeProgram.Name})";
            var html = $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #e2e8f0;border-radius:8px;overflow:hidden;'>
  <div style='background:#15192B;color:#ffffff;padding:18px 24px;'>
    <h2 style='margin:0;font-size:18px;'>{activeProgram.Name}</h2>
  </div>
  <div style='padding:24px;color:#0f172a;line-height:1.6;'>
    <p>Hi <strong>{customerName}</strong>,</p>
    <p>Thank you for your recent payment (<strong>{payment.ReferenceNumber}</strong>) for repair job <strong>{jobNumber}</strong>.</p>
    <div style='background:#eff6ff;border:1px solid #bfdbfe;border-radius:6px;padding:14px 18px;margin:16px 0;'>
      <p style='margin:0;font-size:16px;'><strong>You earned {earnedPoints:N0} points!</strong></p>
      <p style='margin:6px 0 0 0;color:#1d4ed8;'>Your new balance is <strong>{account.PointsBalance:N0} points</strong>.</p>
    </div>
    <p style='color:#475569;font-size:13px;'>You can redeem your points on your next service visit once you reach {activeProgram.MinimumRedeemablePoints:N0} points.</p>
  </div>
</div>";

            var emailResult = await _emailService.SendEmailAsync(customer.Email, subject, html, ct);
            _db.Notifications.Add(new Notification
            {
                BranchId = payment.BranchId,
                NotificationType = "LoyaltyPointsEarnedEmail",
                Title = subject,
                Message = $"To {customer.Email}: You earned {earnedPoints} points! New balance: {account.PointsBalance} points.",
                DeliveryStatus = emailResult.Sent ? "Sent" : (emailResult.SkippedNotConfigured ? "Queued (SMTP not configured)" : $"Failed: {emailResult.Error}"),
                CreatedBy = _tenantContext.UserId
            });
        }
    }

    public async Task VoidPaymentAsync(int id, string reason, CancellationToken ct = default)
    {
        var payment = await _db.Payments.Include(p => p.Receipt).FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Payment), id);

        if (!IsActivePaymentStatus(payment.Status))
            throw new DomainException("Only completed or partial payments can be voided.");

        payment.Status = PaymentStatus.Voided;
        payment.VoidOrRefundReason = reason.Trim();
        payment.VoidedOrRefundedAt = DateTime.UtcNow;
        payment.UpdatedBy = _tenantContext.UserId;
        if (payment.Receipt != null) payment.Receipt.IsVoided = true;

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = payment.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "Payment.Voided",
            EntityName = nameof(Payment),
            EntityId = payment.Id.ToString(),
            Details = $"Voided payment {payment.ReferenceNumber}: {reason}"
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task RefundPaymentAsync(int id, string reason, CancellationToken ct = default)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Payment), id);

        if (!IsActivePaymentStatus(payment.Status))
            throw new DomainException("Only completed or partial payments can be refunded.");

        payment.Status = PaymentStatus.Refunded;
        payment.VoidOrRefundReason = reason.Trim();
        payment.VoidedOrRefundedAt = DateTime.UtcNow;
        payment.UpdatedBy = _tenantContext.UserId;

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = payment.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "Payment.Refunded",
            EntityName = nameof(Payment),
            EntityId = payment.Id.ToString(),
            Details = $"Refunded payment {payment.ReferenceNumber}: {reason}"
        });

        await _db.SaveChangesAsync(ct);
    }

    private static PaymentDto Map(Payment p, decimal remainingBalance) => new()
    {
        Id = p.Id,
        BranchId = p.BranchId,
        BranchName = p.Branch?.Name ?? string.Empty,
        CustomerId = p.CustomerId,
        CustomerName = p.Customer != null ? $"{p.Customer.FirstName} {p.Customer.LastName}".Trim() : string.Empty,
        RepairJobId = p.RepairJobId,
        JobNumber = p.RepairJob?.JobNumber ?? string.Empty,
        ReferenceNumber = p.ReferenceNumber,
        ReceiptNumber = p.Receipt?.ReceiptNumber,
        Amount = p.Amount,
        RemainingBalance = remainingBalance,
        PaymentMethod = p.PaymentMethod.ToString(),
        Status = p.Status.ToString(),
        PaidAt = p.PaidAt,
        Notes = p.Notes,
        VoidOrRefundReason = p.VoidOrRefundReason,
        VoidedOrRefundedAt = p.VoidedOrRefundedAt
    };
}
