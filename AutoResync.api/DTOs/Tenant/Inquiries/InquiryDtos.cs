using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Tenant.Inquiries;

public sealed class InquiryDto
{
    public int Id { get; set; }
    public Guid SyncId { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public int? AssignedEmployeeId { get; set; }
    public string? AssignedEmployeeName { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime? LastFollowedUpAt { get; set; }
    public int FollowUpCount { get; set; }
    public int? ConvertedRepairJobId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveInquiryRequestDto
{
    [Required]
    public int BranchId { get; set; }
    public int? CustomerId { get; set; }
    public int? AssignedEmployeeId { get; set; }

    [MaxLength(150)]
    public string? ContactName { get; set; }

    [MaxLength(50)]
    public string? ContactNumber { get; set; }

    [EmailAddress, MaxLength(256)]
    public string? ContactEmail { get; set; }

    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public InquiryStatus Status { get; set; } = InquiryStatus.New;

    [MaxLength(1000)]
    public string? Remarks { get; set; }

    public DateTime? FollowUpDate { get; set; }
}

public sealed class LogInquiryFollowUpRequestDto
{
    [Required, MaxLength(1000)]
    public string Remarks { get; set; } = string.Empty;

    public DateTime? NextFollowUpDate { get; set; }
    public InquiryStatus? Status { get; set; }
}

public sealed class InquiryQueryDto
{
    public string? Search { get; set; }
    public InquiryStatus? Status { get; set; }
    public int? BranchId { get; set; }
    public bool? IsConverted { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class ConvertInquiryToCustomerRequestDto
{
    public Guid? CustomerSyncId { get; set; }

    [MaxLength(50)]
    public string? CustomerCode { get; set; }
}

public sealed class ConvertInquiryToCustomerResponseDto
{
    public int CustomerId { get; set; }
    public Guid CustomerSyncId { get; set; }
}
