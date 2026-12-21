using System.ComponentModel.DataAnnotations;
using AutoResync.domain.Enums;

namespace AutoResync.api.DTOs.Tenant.RepairJobs;

public sealed class RepairJobDto
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string VehicleSummary { get; set; } = string.Empty;
    public string JobNumber { get; set; } = string.Empty;
    public string ReportedIssue { get; set; } = string.Empty;
    public string? InspectionNotes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? LatestRemarks { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? AssignedMechanicName { get; set; }
    public string AssignedMechanicPerformance { get; set; } = "-";
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<RepairJobServiceItemDto> Services { get; set; } = new();
}

public sealed class RepairJobServiceItemDto
{
    public int Id { get; set; }
    public string ServiceCategory { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CreateRepairJobRequestDto
{
    [Required] public int BranchId { get; set; }
    [Required] public int CustomerId { get; set; }
    [Required] public int VehicleId { get; set; }
    [Required, MaxLength(2000)] public string ReportedIssue { get; set; } = string.Empty;
    [MaxLength(2000)] public string? InspectionNotes { get; set; }
    public decimal EstimatedCost { get; set; }
    public int? MechanicEmployeeId { get; set; }
}

public sealed class UpdateRepairJobRequestDto
{
    [Required, MaxLength(2000)] public string ReportedIssue { get; set; } = string.Empty;
    [MaxLength(2000)] public string? InspectionNotes { get; set; }
    public decimal EstimatedCost { get; set; }
}

public sealed class AddRepairServiceRequestDto
{
    [Required, MaxLength(100)] public string ServiceCategory { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string ServiceName { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    [Range(1, 100)] public int Quantity { get; set; } = 1;
    [Range(0, 10000000)] public decimal UnitPrice { get; set; }
}

public sealed class UpdateRepairStatusRequestDto
{
    [Required] public RepairJobStatus NewStatus { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}

public sealed class AssignMechanicRequestDto
{
    [Required] public int MechanicEmployeeId { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
}

public sealed class RepairJobQueryDto
{
    public string? Search { get; set; }
    public RepairJobStatus? Status { get; set; }
    public int? BranchId { get; set; }
    public int? MechanicEmployeeId { get; set; }
    public bool IncludeArchived { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class MechanicWorkloadDto
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public int ActiveAssignedJobs { get; set; }
    public int CompletedJobs { get; set; }
    public double CompletionRate { get; set; }
    public double? AverageRating { get; set; }
    public string PerformanceIndicator { get; set; } = "New";
    public string Availability => ActiveAssignedJobs == 0 ? "Available" : (ActiveAssignedJobs < 3 ? "Moderate" : "Busy");
}
