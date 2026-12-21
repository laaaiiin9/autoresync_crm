using AutoResync.api.DTOs.Tenant.Equipment;
using AutoResync.api.DTOs.Tenant.RepairJobs;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Tenant;

public interface IRepairJobService
{
    Task<PagedResult<RepairJobDto>> GetAllAsync(RepairJobQueryDto query, CancellationToken ct = default);
    Task<RepairJobDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RepairJobDto> CreateAsync(CreateRepairJobRequestDto request, CancellationToken ct = default);
    Task<RepairJobDto> UpdateAsync(int id, UpdateRepairJobRequestDto request, CancellationToken ct = default);
    Task<RepairJobDto> AddServiceAsync(int id, AddRepairServiceRequestDto request, CancellationToken ct = default);
    Task<IReadOnlyList<RepairJobServiceItemDto>> GetServicesAsync(int repairJobId, CancellationToken ct = default);
    Task<RepairJobDto> UpdateStatusAsync(int id, UpdateRepairStatusRequestDto request, CancellationToken ct = default);
    Task<RepairJobDto> AssignMechanicAsync(int id, AssignMechanicRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<MechanicWorkloadDto>> GetMechanicWorkloadsAsync(int? branchId, CancellationToken ct = default);
}

public interface IEquipmentService
{
    Task<PagedResult<EquipmentDto>> GetAllAsync(EquipmentQueryDto query, CancellationToken ct = default);
    Task<EquipmentDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<EquipmentDto> CreateAsync(SaveEquipmentRequestDto request, CancellationToken ct = default);
    Task<EquipmentDto> UpdateAsync(int id, SaveEquipmentRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<EquipmentDto> AddStockAsync(int id, int quantityToAdd, CancellationToken ct = default);
    Task<EquipmentDto> DeductStockAsync(int id, DeductEquipmentStockRequestDto request, CancellationToken ct = default);

    Task<PagedResult<EquipmentRequestDto>> GetRequestsAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<EquipmentRequestDto> CreateRequestAsync(CreateEquipmentRequestDto request, CancellationToken ct = default);
    Task ApproveRequestAsync(int requestId, CancellationToken ct = default);
    Task SubmitReturnAsync(int requestId, CancellationToken ct = default);
    Task ReturnRequestAsync(int requestId, VerifyEquipmentReturnDto? request = null, CancellationToken ct = default);
}
