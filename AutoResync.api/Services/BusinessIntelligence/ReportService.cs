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
            "overall-branch" => await BuildOverallBranchReportAsync(start, end, filter.BranchId, ct),
            "payment-history" or "revenue-summary" => await BuildPaymentHistoryAsync(start, end, filter.BranchId, ct),
            "outstanding-payments" => await BuildOutstandingPaymentsAsync(start, end, filter.BranchId, ct),
            "repair-summary" => await BuildRepairSummaryAsync(start, end, filter.BranchId, ct),
            "equipment-availability" => await BuildEquipmentReportAsync(start, end, filter.BranchId, ct),
            _ => await BuildPaymentHistoryAsync(start, end, filter.BranchId, ct)
        };
    }

    private async Task<DetailedReportResponseDto> BuildOverallBranchReportAsync(DateTime start, DateTime end, int? branchId, CancellationToken ct)
    {
        var branchQ = _db.Branches.AsNoTracking().Where(b => !b.IsDeleted);
        if (_ctx.AuthorizedBranchIds.Count > 0) branchQ = branchQ.Where(b => _ctx.AuthorizedBranchIds.Contains(b.Id));
        if (branchId.HasValue) branchQ = branchQ.Where(b => b.Id == branchId.Value);
        var branches = await branchQ.OrderBy(b => b.Name).ToListAsync(ct);
        var branchIds = branches.Select(b => b.Id).ToHashSet();

        var jobs = await _db.RepairJobs
            .Include(j => j.Branch).Include(j => j.Customer).Include(j => j.Vehicle)
            .AsNoTracking()
            .Where(j => branchIds.Contains(j.BranchId) && j.CreatedAt >= start && j.CreatedAt <= end)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync(ct);

        var payments = await _db.Payments
            .Include(p => p.Branch).Include(p => p.Customer).Include(p => p.RepairJob)
            .AsNoTracking()
            .Where(p => branchIds.Contains(p.BranchId) && p.PaidAt >= start && p.PaidAt <= end)
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync(ct);

        var customers = await _db.Customers.AsNoTracking()
            .Where(c => branchIds.Contains(c.BranchId))
            .Select(c => c.BranchId)
            .ToListAsync(ct);

        var inquiries = await _db.CustomerInquiries
            .Include(i => i.Branch)
            .AsNoTracking()
            .Where(i => branchIds.Contains(i.BranchId) && i.CreatedAt >= start && i.CreatedAt <= end)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

        var equipment = await _db.Equipment
            .Include(e => e.Branch)
            .AsNoTracking()
            .Where(e => branchIds.Contains(e.BranchId))
            .OrderBy(e => e.Name)
            .ToListAsync(ct);

        var feedback = await _db.CustomerFeedback
            .Include(f => f.Branch).Include(f => f.Customer)
            .AsNoTracking()
            .Where(f => branchIds.Contains(f.BranchId) && f.CreatedAt >= start && f.CreatedAt <= end)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);

        var rows = new List<DetailedReportRowDto>();
        decimal grandRev = 0m;
        decimal grandOut = 0m;

        foreach (var b in branches)
        {
            var bJobs = jobs.Where(j => j.BranchId == b.Id).ToList();
            int completed = bJobs.Count(j => j.Status == RepairJobStatus.Completed);
            decimal rev = payments.Where(p => p.BranchId == b.Id && (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial)).Sum(p => p.Amount);
            decimal jobVal = bJobs.Where(j => j.Status != RepairJobStatus.Cancelled).Sum(j => j.TotalCost);
            decimal outstanding = Math.Max(0m, jobVal - rev);
            int custCount = customers.Count(id => id == b.Id);
            int inqCount = inquiries.Count(i => i.BranchId == b.Id);
            int eqAvail = equipment.Where(e => e.BranchId == b.Id).Sum(e => e.AvailableQuantity);
            int eqTotal = equipment.Where(e => e.BranchId == b.Id).Sum(e => e.TotalQuantity);
            int compCount = feedback.Count(f => f.BranchId == b.Id && f.IsComplaint);

            grandRev += rev;
            grandOut += outstanding;

            rows.Add(new DetailedReportRowDto
            {
                Col1 = b.Name,
                Col2 = "Branch Overview",
                Col3 = b.Code ?? $"BR-{b.Id}",
                Col4 = $"{start:MMM dd} - {end:MMM dd, yyyy}",
                Col5 = $"Jobs: {completed}/{bJobs.Count} completed | Customers: {custCount} | Inquiries: {inqCount} | Equipment: {eqAvail}/{eqTotal} avail | Complaints: {compCount} | Outstanding: ₱{outstanding:N2}",
                NumericValue = rev
            });
        }

        foreach (var p in payments)
        {
            var custName = p.Customer != null ? $"{p.Customer.FirstName} {p.Customer.LastName}".Trim() : "-";
            rows.Add(new DetailedReportRowDto
            {
                Col1 = p.Branch?.Name ?? "-",
                Col2 = "Payment",
                Col3 = p.ReferenceNumber,
                Col4 = p.PaidAt.ToString("MMM dd, yyyy"),
                Col5 = $"Customer: {custName} | Job: {p.RepairJob?.JobNumber ?? "-"} | Method: {p.PaymentMethod} | Status: {p.Status}",
                NumericValue = (p.Status == PaymentStatus.Completed || p.Status == PaymentStatus.Partial) ? p.Amount : 0m
            });
        }

        foreach (var j in jobs)
        {
            var custName = j.Customer != null ? $"{j.Customer.FirstName} {j.Customer.LastName}".Trim() : "-";
            var plate = j.Vehicle != null ? $"{j.Vehicle.PlateNumber} {j.Vehicle.Make} {j.Vehicle.Model}".Trim() : "-";
            rows.Add(new DetailedReportRowDto
            {
                Col1 = j.Branch?.Name ?? "-",
                Col2 = "Repair Job",
                Col3 = j.JobNumber,
                Col4 = j.CreatedAt.ToString("MMM dd, yyyy"),
                Col5 = $"Customer: {custName} | Vehicle: {plate} | Issue: {j.ReportedIssue} | Status: {j.Status}",
                NumericValue = j.TotalCost
            });
        }

        foreach (var inq in inquiries)
        {
            rows.Add(new DetailedReportRowDto
            {
                Col1 = inq.Branch?.Name ?? "-",
                Col2 = "Inquiry",
                Col3 = inq.ReferenceNumber,
                Col4 = inq.CreatedAt.ToString("MMM dd, yyyy"),
                Col5 = $"Contact: {inq.ContactName} ({inq.ContactNumber}) | Subject: {inq.Subject} | Status: {inq.Status} | {(inq.CustomerId.HasValue ? "Converted" : "Lead")}",
                NumericValue = 0m
            });
        }

        foreach (var eq in equipment)
        {
            rows.Add(new DetailedReportRowDto
            {
                Col1 = eq.Branch?.Name ?? "-",
                Col2 = "Equipment",
                Col3 = eq.EquipmentCode,
                Col4 = eq.CreatedAt.ToString("MMM dd, yyyy"),
                Col5 = $"{eq.Name} ({eq.Category}) | Condition: {eq.Condition} | Status: {eq.Status} | Units: {eq.AvailableQuantity}/{eq.TotalQuantity} available",
                NumericValue = 0m
            });
        }

        foreach (var f in feedback)
        {
            var custName = f.Customer != null ? $"{f.Customer.FirstName} {f.Customer.LastName}".Trim() : "-";
            rows.Add(new DetailedReportRowDto
            {
                Col1 = f.Branch?.Name ?? "-",
                Col2 = f.IsComplaint ? "Complaint" : "Feedback",
                Col3 = f.ReferenceNumber,
                Col4 = f.CreatedAt.ToString("MMM dd, yyyy"),
                Col5 = $"Customer: {custName} | Subject: {f.Subject} | Category: {f.Category} | Status: {f.Status}{(f.Rating.HasValue ? $" | Rating: {f.Rating.Value}/5" : "")}",
                NumericValue = 0m
            });
        }

        return new DetailedReportResponseDto
        {
            ReportTitle = "Overall Branch Report (All Modules)",
            Description = "Complete cross-module operational and financial report per branch.",
            StartDate = start,
            EndDate = end,
            Headers = new[] { "Branch", "Module", "Reference", "Date", "Full Details", "Amount (₱)" },
            Rows = rows,
            TotalAmount = grandRev,
            SummaryText = $"{branches.Count} branch(es) | {rows.Count} total record(s) | {jobs.Count} jobs, {payments.Count} payments, {inquiries.Count} inquiries, {equipment.Count} equipment, {feedback.Count} feedback/complaints | Net Revenue: ₱{grandRev:N2} | Outstanding: ₱{grandOut:N2}"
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
