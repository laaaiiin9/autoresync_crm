using AutoResync.domain.Entities.Tenant.Branches;

namespace AutoResync.domain.Entities.Tenant.Authentication;

public class UserBranch
{
    public int UserId { get; set; }
    public int BranchId { get; set; }
    public bool IsPrimary { get; set; }

    public User User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
