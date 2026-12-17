using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Employees;

namespace AutoResync.domain.Entities.Tenant.Equipment;

public class EquipmentTransaction : BaseEntity
{
    public int EquipmentId { get; set; }
    public int? EquipmentRequestId { get; set; }
    public int EmployeeId { get; set; }
    public string TransactionType { get; set; } = string.Empty; // Borrowed, Returned, MaintenanceOut, MaintenanceIn
    public int Quantity { get; set; } = 1;
    public string? ConditionNotes { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public Equipment Equipment { get; set; } = null!;
    public EquipmentRequest? EquipmentRequest { get; set; }
    public Employee Employee { get; set; } = null!;
}
