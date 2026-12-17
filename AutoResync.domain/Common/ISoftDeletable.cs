namespace AutoResync.domain.Common;

/// <summary>
/// Contract for entities that support soft deletion (archiving/deactivation)
/// rather than permanent deletion.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
    int? DeletedBy { get; set; }
}
