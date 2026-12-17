using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Equipment;

public class EquipmentRequestItem : BaseEntity
{
    public int EquipmentRequestId { get; set; }
    public int EquipmentId { get; set; }
    public int QuantityRequested { get; set; } = 1;
    public int QuantityReturned { get; set; }

    public EquipmentRequest EquipmentRequest { get; set; } = null!;
    public Equipment Equipment { get; set; } = null!;
}
