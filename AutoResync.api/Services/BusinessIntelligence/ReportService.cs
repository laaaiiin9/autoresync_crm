using AutoResync.api.DTOs.Tenant.Reports;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.BusinessIntelligence;

public interface IReportService
{
    Task<DetailedReportResponseDto> GenerateReportAsync(string reportType, BiFilterQueryDto filter, CancellationToken ct = default);
}

public sealed class ReportService : IReportService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _ctx;

    public ReportService(TenantDbContext db, ITenantContext ctx)
    {
        _db = db;
        _ctx = ctx;
    }

    public async Task<DetailedReportResponseDto> GenerateReportAsync(string reportType, BiFilterQueryDto filter, CancellationToken ct = default)
    {
        var (start, end) = KpiService.NormalizeRange(filter);

        return reportType.ToLowerInvariant() switch
        {
            "payment-history" or "revenue-summary" => await BuildPaymentHistoryAsync(start, end, filter.BranchId, ct),
            "outstanding-payments" => await BuildOutstandingPaymentsAsync(start, end, filter.BranchId, ct),
            "repair-summary" => await BuildRepairSummaryAsync(start, end, filter.BranchId, ct),
            "equipment-availability" => await BuildEquipmentReportAsync(start, end, filter.BranchId, ct),
            _ => await BuildPaymentHistoryAsync(start, end, filter.BranchId, ct)
        };
    }

    private async Task<DetailedReportResponseDto> BuildPaymentHistoryAsync(DateTime start, DateTime end, int? branchId, CancellationToken ct)
    {
        var q = _db.Payments.Include(p => p.Customer).Include(p => p.RepairJob).Include(p => p.Branch).AsNoTracking()
            .Where(p => p.PaidAt >= start && p.PaidAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(p => _ctx.AuthorizedBranchIds.Contains(p.BranchId));
        if (branchId.HasValue) q = q.Where(p => p.BranchId == branchId.Value);

        var rows = await q.OrderByDescending(p => p.PaidAt).Select(p => new DetailedReportRowDto
        {
            Col1 = p.ReferenceNumber,
            Col2 = p.PaidAt.ToString("MMMM dd, yyyy"),
            Col3 = (p.Customer.FirstName + " " + p.Customer.LastName).Trim(),
            Col4 = $"{p.PaymentMethod} ({p.Status})",
            Col5 = p.Branch.Name,
            NumericValue = (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) ? p.Amount : 0m
        }).ToListAsync(ct);

        var total = rows.Sum(r => r.NumericValue);
        return new DetailedReportResponseDto
        {
            ReportTitle = "Revenue & Payment History Report",
            Description = "All recorded customer payments within the selected reporting period.",
            StartDate = start,
            EndDate = end,
            Headers = new[] { "Reference", "Date", "Customer", "Method & Status", "Branch", "Valid Amount (₱)" },
            Rows = rows,
            TotalAmount = total,
            SummaryText = $"{rows.Count} transaction(s) | Net Completed Revenue: ₱{total:N2}"
        };
    }

    private async Task<DetailedReportResponseDto> BuildOutstandingPaymentsAsync(DateTime start, DateTime end, int? branchId, CancellationToken ct)
    {
        var q = _db.RepairJobs.Include(j => j.Customer).Include(j => j.Vehicle).Include(j => j.Payments).AsNoTracking()
            .Where(j => j.Status != RepairJobStatus.Cancelled && j.CreatedAt >= start && j.CreatedAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(j => _ctx.AuthorizedBranchIds.Contains(j.BranchId));
        if (branchId.HasValue) q = q.Where(j => j.BranchId == branchId.Value);

        var jobs = await q.ToListAsync(ct);
        var rows = new List<DetailedReportRowDto>();
        foreach (var j in jobs)
        {
            var paid = j.Payments.Where(p => p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial).Sum(p => p.Amount);
            var balance = j.TotalCost - paid;
            if (balance > 0)
            {
                rows.Add(new DetailedReportRowDto
                {
                    Col1 = j.JobNumber,
                    Col2 = (j.Customer.FirstName + " " + j.Customer.LastName).Trim(),
                    Col3 = j.Vehicle.PlateNumber,
                    Col4 = j.Status.ToString(),
                    Col5 = $"Total ₱{j.TotalCost:N2} / Paid ₱{paid:N2}",
                    NumericValue = balance
                });
            }
        }

        var total = rows.Sum(r => r.NumericValue);
        return new DetailedReportResponseDto
        {
            ReportTitle = "Outstanding Payments Report",
            Description = "Repair jobs with remaining unpaid balances.",
            StartDate = start,
            EndDate = end,
            Headers = new[] { "Job No.", "Customer", "Plate", "Status", "Total vs Paid", "Balance Due (₱)" },
            Rows = rows,
            TotalAmount = total,
            SummaryText = $"{rows.Count} unpaid job(s) | Total Outstanding: ₱{total:N2}"
        };
    }

    private async Task<DetailedReportResponseDto> BuildRepairSummaryAsync(DateTime start, DateTime end, int? branchId, CancellationToken ct)
    {
        var q = _db.RepairJobs.Include(j => j.Customer).Include(j => j.Vehicle).Include(j => j.Branch).AsNoTracking()
            .Where(j => j.CreatedAt >= start && j.CreatedAt <= end);

        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(j => _ctx.AuthorizedBranchIds.Contains(j.BranchId));
        if (branchId.HasValue) q = q.Where(j => j.BranchId == branchId.Value);

        var rows = await q.OrderByDescending(j => j.CreatedAt).Select(j => new DetailedReportRowDto
        {
            Col1 = j.JobNumber,
            Col2 = j.CreatedAt.ToString("yyyy-MM-dd"),
            Col3 = (j.Customer.FirstName + " " + j.Customer.LastName).Trim(),
            Col4 = $"{j.Vehicle.PlateNumber} — {j.Status}",
            Col5 = j.Branch.Name,
            NumericValue = j.TotalCost
        }).ToListAsync(ct);

        var total = rows.Sum(r => r.NumericValue);
        return new DetailedReportResponseDto
        {
            ReportTitle = "Repair Job Summary Report",
            Description = "Operational overview of repair jobs created in the selected period.",
            StartDate = start,
            EndDate = end,
            Headers = new[] { "Job No.", "Created", "Customer", "Vehicle & Status", "Branch", "Job Total (₱)" },
            Rows = rows,
            TotalAmount = total,
            SummaryText = $"{rows.Count} repair job(s) | Combined Value: ₱{total:N2}"
        };
    }

    private async Task<DetailedReportResponseDto> BuildEquipmentReportAsync(DateTime start, DateTime end, int? branchId, CancellationToken ct)
    {
        var q = _db.Equipment.Include(e => e.Branch).AsNoTracking();
        if (_ctx.AuthorizedBranchIds.Count > 0) q = q.Where(e => _ctx.AuthorizedBranchIds.Contains(e.BranchId));
        if (branchId.HasValue) q = q.Where(e => e.BranchId == branchId.Value);

        var rows = await q.OrderBy(e => e.Name).Select(e => new DetailedReportRowDto
        {
            Col1 = e.EquipmentCode,
            Col2 = e.Name,
            Col3 = e.Category,
            Col4 = $"{e.Condition} ({e.Status})",
            Col5 = e.Branch.Name,
            NumericValue = e.AvailableQuantity
        }).ToListAsync(ct);

        return new DetailedReportResponseDto
        {
            ReportTitle = "Equipment Availability Report",
            Description = "Current condition, status, and available units of reusable shop tools.",
            StartDate = start,
            EndDate = end,
            Headers = new[] { "Code", "Equipment", "Category", "Condition & Status", "Branch", "Available Qty" },
            Rows = rows,
            TotalAmount = rows.Sum(r => r.NumericValue),
            SummaryText = $"{rows.Count} equipment item(s) | Total Available Units: {rows.Sum(r => r.NumericValue):N0}"
        };
    }
}
