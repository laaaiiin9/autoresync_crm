using AutoResync.api.DTOs.Tenant.Inquiries;
using AutoResync.api.Helpers;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class InquiryService : IInquiryService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenantContext;

    public InquiryService(TenantDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<InquiryDto>> GetAllAsync(InquiryQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.CustomerInquiries.IgnoreQueryFilters() : _db.CustomerInquiries.AsQueryable();
        q = q.Include(i => i.Branch).Include(i => i.AssignedEmployee).AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
            q = q.Where(i => _tenantContext.AuthorizedBranchIds.Contains(i.BranchId));
        if (query.BranchId.HasValue) q = q.Where(i => i.BranchId == query.BranchId.Value);
        if (query.Status.HasValue) q = q.Where(i => i.Status == query.Status.Value);
        if (query.IsConverted.HasValue)
            q = query.IsConverted.Value ? q.Where(i => i.CustomerId != null) : q.Where(i => i.CustomerId == null);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(i =>
                i.ReferenceNumber.ToLower().Contains(term) ||
                i.ContactName.ToLower().Contains(term) ||
                i.Subject.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(i => i.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(i => Map(i)).ToListAsync(ct);

        return new PagedResult<InquiryDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<InquiryDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.CustomerInquiries.IgnoreQueryFilters()
            .Include(i => i.Branch).Include(i => i.AssignedEmployee)
            .AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), id);
        return Map(entity);
    }

    public async Task<InquiryDto> CreateAsync(SaveInquiryRequestDto request, CancellationToken ct = default)
    {
        var (contactName, contactNumber, contactEmail) = await ResolveContactInfoAsync(request, ct);

        var refNo = $"INQ-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var entity = new CustomerInquiry
        {
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            AssignedEmployeeId = request.AssignedEmployeeId,
            ReferenceNumber = refNo,
            ContactName = contactName,
            ContactNumber = contactNumber,
            ContactEmail = contactEmail,
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            Status = request.Status,
            Remarks = request.Remarks?.Trim(),
            FollowUpDate = request.FollowUpDate,
            CreatedBy = _tenantContext.UserId
        };

        _db.CustomerInquiries.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<InquiryDto> UpdateAsync(int id, SaveInquiryRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.CustomerInquiries.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), id);

        var (contactName, contactNumber, contactEmail) = await ResolveContactInfoAsync(request, ct);

        entity.BranchId = request.BranchId;
        if (request.CustomerId.HasValue)
        {
            entity.CustomerId = request.CustomerId;
        }
        entity.AssignedEmployeeId = request.AssignedEmployeeId;
        entity.ContactName = contactName;
        entity.ContactNumber = contactNumber;
        entity.ContactEmail = contactEmail;
        entity.Subject = request.Subject.Trim();
        entity.Description = request.Description.Trim();
        entity.Status = request.Status;
        entity.Remarks = request.Remarks?.Trim();
        entity.FollowUpDate = request.FollowUpDate;
        entity.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    private async Task<(string Name, string Number, string? Email)> ResolveContactInfoAsync(
        SaveInquiryRequestDto request,
        CancellationToken ct)
    {
        if (request.CustomerId.HasValue)
        {
            var customer = await _db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, ct)
                ?? throw new NotFoundException(nameof(Customer), request.CustomerId.Value);

            var fullName = $"{customer.FirstName} {customer.LastName}".Trim();
            var name = string.IsNullOrWhiteSpace(request.ContactName) ? fullName : request.ContactName.Trim();
            var number = string.IsNullOrWhiteSpace(request.ContactNumber)
                ? customer.ContactNumber
                : PhoneNormalizer.NormalizeE164(request.ContactNumber);
            var email = string.IsNullOrWhiteSpace(request.ContactEmail) ? customer.Email : request.ContactEmail.Trim();
            return (name, number, email);
        }

        if (string.IsNullOrWhiteSpace(request.ContactName) || string.IsNullOrWhiteSpace(request.ContactNumber))
        {
            throw new DomainException("Contact Name and Contact Number are required for a new customer inquiry.");
        }

        return (
            request.ContactName.Trim(),
            PhoneNormalizer.NormalizeE164(request.ContactNumber),
            string.IsNullOrWhiteSpace(request.ContactEmail) ? null : request.ContactEmail.Trim());
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.CustomerInquiries.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), id);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.CustomerInquiries.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), id);

        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<InquiryDto> LogFollowUpAsync(int inquiryId, LogInquiryFollowUpRequestDto request, CancellationToken ct = default)
    {
        var inquiry = await _db.CustomerInquiries.FirstOrDefaultAsync(i => i.Id == inquiryId, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), inquiryId);

        var note = request.Remarks.Trim();
        var stamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
        var entry = $"[Follow-up #{inquiry.FollowUpCount + 1} @ {stamp}] {note}";

        inquiry.Remarks = string.IsNullOrWhiteSpace(inquiry.Remarks)
            ? entry
            : $"{inquiry.Remarks}\n{entry}";
        inquiry.FollowUpCount++;
        inquiry.LastFollowedUpAt = DateTime.UtcNow;
        inquiry.FollowUpDate = request.NextFollowUpDate;

        if (request.Status.HasValue)
        {
            inquiry.Status = request.Status.Value;
        }
        else if (inquiry.Status == InquiryStatus.New)
        {
            inquiry.Status = InquiryStatus.InProgress;
        }

        inquiry.UpdatedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(inquiry.Id, ct);
    }

    public async Task<int> ConvertToCustomerAsync(int inquiryId, CancellationToken ct = default)
    {
        var inquiry = await _db.CustomerInquiries.FirstOrDefaultAsync(i => i.Id == inquiryId, ct)
            ?? throw new NotFoundException(nameof(CustomerInquiry), inquiryId);

        if (inquiry.CustomerId.HasValue)
        {
            throw new ConflictException("This inquiry has already been converted to a customer.");
        }

        var parts = inquiry.ContactName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var customer = new Customer
        {
            BranchId = inquiry.BranchId,
            CustomerCode = $"CUST-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            FirstName = parts.Length > 0 ? parts[0] : inquiry.ContactName,
            LastName = parts.Length > 1 ? parts[1] : "-",
            Email = inquiry.ContactEmail,
            ContactNumber = inquiry.ContactNumber,
            IsActive = true,
            CreatedBy = _tenantContext.UserId
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);

        inquiry.CustomerId = customer.Id;
        inquiry.Status = InquiryStatus.Resolved;
        await _db.SaveChangesAsync(ct);

        return customer.Id;
    }

    private static InquiryDto Map(CustomerInquiry i) => new()
    {
        Id = i.Id,
        BranchId = i.BranchId,
        BranchName = i.Branch?.Name ?? string.Empty,
        CustomerId = i.CustomerId,
        AssignedEmployeeId = i.AssignedEmployeeId,
        AssignedEmployeeName = i.AssignedEmployee != null ? $"{i.AssignedEmployee.FirstName} {i.AssignedEmployee.LastName}".Trim() : null,
        ReferenceNumber = i.ReferenceNumber,
        ContactName = i.ContactName,
        ContactNumber = i.ContactNumber,
        ContactEmail = i.ContactEmail,
        Subject = i.Subject,
        Description = i.Description,
        Status = i.Status.ToString(),
        Remarks = i.Remarks,
        FollowUpDate = i.FollowUpDate,
        LastFollowedUpAt = i.LastFollowedUpAt,
        FollowUpCount = i.FollowUpCount,
        ConvertedRepairJobId = i.ConvertedRepairJobId,
        IsDeleted = i.IsDeleted,
        CreatedAt = i.CreatedAt
    };
}
