using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public class TermsVersion : SoftDeletableEntity
{
    public string VersionNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? EffectiveDate { get; set; }
    public DateTime? PublishedAt { get; set; }

    public ICollection<TermsAcceptance> Acceptances { get; set; } = new List<TermsAcceptance>();
}
