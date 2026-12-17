namespace AutoResync.domain.Common;

/// <summary>
/// Base class for entities that support soft deletion and restoration.
/// </summary>
public abstract class SoftDeletableEntity : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int? DeletedBy { get; set; }
}
