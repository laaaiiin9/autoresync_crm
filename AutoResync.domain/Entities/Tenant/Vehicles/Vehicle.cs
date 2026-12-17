using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Customers;

namespace AutoResync.domain.Entities.Tenant.Vehicles;

public class Vehicle : SyncableEntity
{
    public int CustomerId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = "Sedan";
    public string? Color { get; set; }
    public string? Vin { get; set; }
    public int? Mileage { get; set; }
    public bool IsActive { get; set; } = true;

    public Customer Customer { get; set; } = null!;
}
