using AutoResync.api.DTOs.Tenant.Payments;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class PaymentService : IPaymentService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PaymentService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<PaymentDto>> GetAllAsync(PaymentQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = _db.Payments.Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob).Include(p => p.Receipt).AsNoTracking();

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
                p.RepairJob.JobNumber.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(p => p.PaidAt).Skip((page - 1) * size).Take(size)
            .Select(p => Map(p)).ToListAsync(ct);

        return new PagedResult<PaymentDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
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
            .Where(p => p.Status == PaymentStatus.Completed)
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
            Status = PaymentStatus.Completed,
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
            Action = "Payment.Recorded",
            EntityName = nameof(Payment),
            EntityId = payment.Id.ToString(),
            Details = $"Recorded payment {refNo} (Receipt {receiptNo}) for {payment.Amount:N2}."
        });

        await _db.SaveChangesAsync(ct);

        var loaded = await _db.Payments.Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob).Include(p => p.Receipt)
            .AsNoTracking().FirstAsync(p => p.Id == payment.Id, ct);
        return Map(loaded);
    }

    public async Task VoidPaymentAsync(int id, string reason, CancellationToken ct = default)
    {
        var payment = await _db.Payments.Include(p => p.Receipt).FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Payment), id);

        if (payment.Status != PaymentStatus.Completed)
            throw new DomainException("Only completed payments can be voided.");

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

        if (payment.Status != PaymentStatus.Completed)
            throw new DomainException("Only completed payments can be refunded.");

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

    private static PaymentDto Map(Payment p) => new()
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
        PaymentMethod = p.PaymentMethod.ToString(),
        Status = p.Status.ToString(),
        PaidAt = p.PaidAt,
        Notes = p.Notes
    };
}
