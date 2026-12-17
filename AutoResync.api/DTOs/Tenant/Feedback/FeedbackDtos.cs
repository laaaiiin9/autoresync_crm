using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Tenant.Feedback;

public sealed class FeedbackDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int? RepairJobId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsComplaint { get; set; }
    public int? Rating { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Comments { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ResolutionNotes { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveFeedbackRequestDto
{
    [Required] public int BranchId { get; set; }
    [Required] public int CustomerId { get; set; }
    public int? RepairJobId { get; set; }
    [Required, MaxLength(100)] public string Category { get; set; } = "Feedback";
    public bool IsComplaint { get; set; }
    [Range(1, 5)] public int? Rating { get; set; }
    [Required, MaxLength(200)] public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(2000)] public string Comments { get; set; } = string.Empty;
    public FeedbackStatus Status { get; set; } = FeedbackStatus.Open;
    [MaxLength(2000)] public string? ResolutionNotes { get; set; }
}
