namespace AutoResync.domain.Enums;

public enum RepairJobStatus
{
    Pending = 1,
    Assigned = 2,
    InProgress = 3,
    OnHold = 4,
    AwaitingApproval = 5,
    Completed = 6,
    Cancelled = 7
}
