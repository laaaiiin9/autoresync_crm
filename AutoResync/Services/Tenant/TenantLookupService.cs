using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoResync.Controls.Modals;
using AutoResync.DTOs.Platform;
using AutoResync.DTOs.Tenant;
using AutoResync.Services.Api;
#if NET
using AutoResync.Services.Local;
#endif

namespace AutoResync.Services.Tenant
{
    public sealed class MechanicWorkloadLookupDto
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string BranchName { get; set; }
        public string Availability { get; set; }
        public string PerformanceIndicator { get; set; }
    }

    /// <summary>
    /// Fetches searchable dropdown lookup lists (Branches, Customers, Vehicles, Mechanics, Repair Jobs)
    /// local-first from Local SQL Server, falling back to the REST API when needed.
    /// </summary>
    public sealed class TenantLookupService
    {
        private readonly ApiClient _apiClient;

        public TenantLookupService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<List<LookupItem>> GetBranchesAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("branches");
            if (local != null) return local;
#endif
            PagedResultDto<BranchDto> page = await _apiClient.GetJsonAsync<PagedResultDto<BranchDto>>(
                "api/branches?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<BranchDto>())
                .Select(b => new LookupItem
                {
                    Value = b.Id.ToString(),
                    Label = string.Format("{0} ({1})", b.Name, b.Code)
                })
                .ToList();
        }

        public async Task<List<LookupItem>> GetCustomersAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("customers");
            if (local != null) return local;
#endif
            PagedResultDto<CustomerDto> page = await _apiClient.GetJsonAsync<PagedResultDto<CustomerDto>>(
                "api/customers?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<CustomerDto>())
                .Select(c => new LookupItem
                {
                    Value = c.Id.ToString(),
                    Label = string.Format("{0} ({1})", c.FullName, c.CustomerCode)
                })
                .ToList();
        }

        public async Task<List<LookupItem>> GetVehiclesAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("vehicles");
            if (local != null) return local;
#endif
            PagedResultDto<VehicleDto> page = await _apiClient.GetJsonAsync<PagedResultDto<VehicleDto>>(
                "api/vehicles?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<VehicleDto>())
                .Select(v => new LookupItem
                {
                    Value = v.Id.ToString(),
                    Label = string.Format("{0} - {1} {2} {3} ({4})", v.PlateNumber, v.Year, v.Make, v.Model, v.CustomerName)
                })
                .ToList();
        }

        public async Task<List<LookupItem>> GetEmployeesAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("employees");
            if (local != null) return local;
#endif
            PagedResultDto<EmployeeDto> page = await _apiClient.GetJsonAsync<PagedResultDto<EmployeeDto>>(
                "api/employees?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<EmployeeDto>())
                .Select(e => new LookupItem
                {
                    Value = e.Id.ToString(),
                    Label = string.Format("{0} - {1} ({2})", e.FullName, e.Position, e.BranchName)
                })
                .ToList();
        }

        public async Task<List<LookupItem>> GetMechanicsAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("mechanics");
            if (local != null) return local;
#endif
            List<MechanicWorkloadLookupDto> list = await _apiClient.GetJsonAsync<List<MechanicWorkloadLookupDto>>(
                "api/mechanics/workload");
            return (list ?? new List<MechanicWorkloadLookupDto>())
                .Select(m => new LookupItem
                {
                    Value = m.EmployeeId.ToString(),
                    Label = string.Format("{0} - {1} ({2} | {3})",
                        m.FullName,
                        m.BranchName,
                        m.Availability,
                        string.IsNullOrWhiteSpace(m.PerformanceIndicator) ? "New" : m.PerformanceIndicator)
                })
                .ToList();
        }

        public async Task<List<LookupItem>> GetRepairJobsAsync()
        {
#if NET
            List<LookupItem> local = await LocalTenantModuleService.TryGetLookupAsync("repair-jobs");
            if (local != null) return local;
#endif
            PagedResultDto<RepairJobDto> page = await _apiClient.GetJsonAsync<PagedResultDto<RepairJobDto>>(
                "api/repair-jobs?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<RepairJobDto>())
                .Select(r => new LookupItem
                {
                    Value = r.Id.ToString(),
                    Label = string.Format("{0} - {1} ({2}) [{3}]", r.JobNumber, r.CustomerName, r.PlateNumber, r.Status)
                })
                .ToList();
        }
    }
}
