using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Tenant.Equipment;

public sealed class EquipmentDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string EquipmentCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public string Condition { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class SaveEquipmentRequestDto
{
    [Required] public int BranchId { get; set; }
    [Required, MaxLength(50)] public string EquipmentCode { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Category { get; set; } = string.Empty;
    [MaxLength(100)] public string? SerialNumber { get; set; }
    [Required, MaxLength(50)] public string Condition { get; set; } = "Good";
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    [Range(0, 10000)] public int TotalQuantity { get; set; } = 0;
}

public sealed class AddEquipmentStockRequestDto
{
    [Range(1, 10000)] public int QuantityToAdd { get; set; } = 1;
}

public sealed class DeductEquipmentStockRequestDto
{
    [Range(1, 10000)] public int QuantityToDeduct { get; set; } = 1;
    [Required, MaxLength(50)] public string ReasonType { get; set; } = "Damaged / Broken";
    [Required, MaxLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed class EquipmentQueryDto
{
    public string? Search { get; set; }
    public EquipmentStatus? Status { get; set; }
    public int? BranchId { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class EquipmentRequestDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public int RequestedByEmployeeId { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public int? RepairJobId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Purpose { get; set; }
    public string? ReviewRemarks { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public int TotalItems { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class CreateEquipmentRequestDto
{
    public int BranchId { get; set; }
    public int? RequestedByEmployeeId { get; set; }
    public int? RepairJobId { get; set; }
    [MaxLength(500)] public string? Purpose { get; set; }
    [Required] public int EquipmentId { get; set; }
    [Range(1, 100)] public int Quantity { get; set; } = 1;
}

public sealed class VerifyEquipmentReturnDto
{
    [Required, MaxLength(50)] public string Condition { get; set; } = "Good";
    [MaxLength(500)] public string? Remarks { get; set; }
}
