using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Customers;

namespace AutoResync.domain.Entities.Tenant.Loyalty;

public class CustomerLoyaltyAccount : SyncableEntity
{
    public int CustomerId { get; set; }
    public int LoyaltyProgramId { get; set; }
    public int PointsBalance { get; set; }
    public int LifetimePointsEarned { get; set; }
    public int LifetimePointsRedeemed { get; set; }

    public Customer Customer { get; set; } = null!;
    public LoyaltyProgram LoyaltyProgram { get; set; } = null!;
    public ICollection<LoyaltyTransaction> Transactions { get; set; } = new List<LoyaltyTransaction>();
}
