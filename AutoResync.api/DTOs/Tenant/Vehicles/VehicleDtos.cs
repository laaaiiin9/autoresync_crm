using System.ComponentModel.DataAnnotations;

namespace AutoResync.api.DTOs.Tenant.Vehicles;

public sealed class VehicleDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Vin { get; set; }
    public int? Mileage { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class SaveVehicleRequestDto
{
    [Required]
    public int CustomerId { get; set; }

    [Required, MaxLength(30)]
    public string PlateNumber { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Make { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [Range(1950, 2100)]
    public int Year { get; set; }

    [Required, MaxLength(50)]
    public string VehicleType { get; set; } = "Sedan";

    [MaxLength(50)]
    public string? Color { get; set; }

    [MaxLength(50)]
    public string? Vin { get; set; }

    public int? Mileage { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class VehicleQueryDto
{
    public string? Search { get; set; }
    public int? BranchId { get; set; }
    public int? CustomerId { get; set; }
    public string? VehicleType { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
