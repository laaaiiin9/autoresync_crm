using AutoResync.api.DTOs.Tenant.Branches;
using AutoResync.api.DTOs.Tenant.Customers;
using AutoResync.api.DTOs.Tenant.Employees;
using AutoResync.api.DTOs.Tenant.Inquiries;
using AutoResync.api.DTOs.Tenant.Vehicles;
using AutoResync.domain.Common;

namespace AutoResync.api.Interfaces.Tenant;

public interface IBranchService
{
    Task<PagedResult<BranchDto>> GetAllAsync(BranchQueryDto query, CancellationToken ct = default);
    Task<BranchDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<BranchDto> CreateAsync(SaveBranchRequestDto request, CancellationToken ct = default);
    Task<BranchDto> UpdateAsync(int id, SaveBranchRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<BranchPlanLimitDto> GetPlanLimitAsync(CancellationToken ct = default);
}

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetAllAsync(EmployeeQueryDto query, CancellationToken ct = default);
    Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequestDto request, CancellationToken ct = default);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<EmployeeAccountInfoDto> GetAccountInfoAsync(int id, CancellationToken ct = default);
    Task<EmployeeAccountInfoDto> RecoverAccountAsync(int id, RecoverEmployeeAccountRequestDto request, CancellationToken ct = default);
}

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> GetAllAsync(CustomerQueryDto query, CancellationToken ct = default);
    Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CustomerDto> CreateAsync(SaveCustomerRequestDto request, CancellationToken ct = default);
    Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
}

public interface IVehicleService
{
    Task<PagedResult<VehicleDto>> GetAllAsync(VehicleQueryDto query, CancellationToken ct = default);
    Task<VehicleDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<VehicleDto> CreateAsync(SaveVehicleRequestDto request, CancellationToken ct = default);
    Task<VehicleDto> UpdateAsync(int id, SaveVehicleRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
}

public interface IInquiryService
{
    Task<PagedResult<InquiryDto>> GetAllAsync(InquiryQueryDto query, CancellationToken ct = default);
    Task<InquiryDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<InquiryDto> CreateAsync(SaveInquiryRequestDto request, CancellationToken ct = default);
    Task<InquiryDto> UpdateAsync(int id, SaveInquiryRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task<InquiryDto> LogFollowUpAsync(int inquiryId, LogInquiryFollowUpRequestDto request, CancellationToken ct = default);
    Task<ConvertInquiryToCustomerResponseDto> ConvertToCustomerAsync(
        int inquiryId,
        ConvertInquiryToCustomerRequestDto request,
        CancellationToken ct = default);
}
