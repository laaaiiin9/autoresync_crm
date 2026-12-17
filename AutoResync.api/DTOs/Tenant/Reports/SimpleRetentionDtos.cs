using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Reports;

public sealed class SimpleRetentionCandidateDto
{
    public int CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public int CompletedRepairs { get; set; }
    public DateTime? LastVisitDate { get; set; }
    public string BiFinding { get; set; } = string.Empty;
    public string SuggestedAction { get; set; } = string.Empty;
}

public sealed class ExecuteSimpleRetentionRequestDto
{
    public int? CustomerId { get; set; }

    [Required, MaxLength(120)]
    public string ActionType { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string BiFinding { get; set; } = string.Empty;

    [Required, MaxLength(800)]
    public string ReasonAndNotes { get; set; } = string.Empty;
}

public sealed class SimpleRetentionLogDto
{
    public int Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}
