using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Platform.Terms;

public sealed class TermsVersionDto
{
    public int Id { get; set; }
    public string VersionNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? EffectiveDate { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int AcceptanceCount { get; set; }
    public bool IsDeleted { get; set; }
    public string StateLabel => IsArchived ? "Archived" : (IsPublished ? "Published" : "Draft");
}

public sealed class SaveTermsVersionRequestDto
{
    [Required, MaxLength(50)] public string VersionNumber { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [Required] public string Content { get; set; } = string.Empty;
    public DateTime? EffectiveDate { get; set; }
}
