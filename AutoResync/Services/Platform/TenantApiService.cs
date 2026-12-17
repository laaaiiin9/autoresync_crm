using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Api;

namespace AutoResync.Services.Platform
{
    public sealed class TenantApiService
    {
        private readonly ApiClient _apiClient;

        public TenantApiService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public Task<PagedResultDto<TenantListItemDto>> GetTenantsAsync(
            int pageNumber,
            int pageSize,
            string search,
            string statusFilter,
            bool includeArchived)
        {
            var queryParts = new List<string>
            {
                "pageNumber=" + pageNumber,
                "pageSize=" + pageSize,
                "includeArchived=" + (includeArchived ? "true" : "false")
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                queryParts.Add("search=" + Uri.EscapeDataString(search));
            }

            if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
            {
                queryParts.Add("status=" + Uri.EscapeDataString(statusFilter));
            }

            string url = "api/platform/tenants?" + string.Join("&", queryParts);
            return _apiClient.GetJsonAsync<PagedResultDto<TenantListItemDto>>(url);
        }

        public Task<TenantDetailDto> GetByIdAsync(int id)
        {
            return _apiClient.GetJsonAsync<TenantDetailDto>("api/platform/tenants/" + id);
        }

        public Task<TenantProvisioningResponseDto> RegisterAndProvisionAsync(RegisterTenantRequestDto request)
        {
            return _apiClient.PostJsonAsync<RegisterTenantRequestDto, TenantProvisioningResponseDto>(
                "api/platform/tenants",
                request);
        }

        public Task<TenantDetailDto> UpdateAsync(int id, UpdateTenantRequestDto request)
        {
            return _apiClient.PutJsonAsync<UpdateTenantRequestDto, TenantDetailDto>(
                "api/platform/tenants/" + id,
                request);
        }

        public Task SoftDeleteAsync(int id)
        {
            return _apiClient.DeleteAsync("api/platform/tenants/" + id);
        }

        public Task RestoreAsync(int id)
        {
            return _apiClient.PostEmptyAsync("api/platform/tenants/" + id + "/restore");
        }

        public Task ActivateAsync(int id)
        {
            return _apiClient.PostEmptyAsync("api/platform/tenants/" + id + "/activate");
        }

        public Task SuspendAsync(int id, string reason)
        {
            return _apiClient.PostJsonAsync<object, object>(
                "api/platform/tenants/" + id + "/suspend",
                new { Reason = reason });
        }

        public Task<OwnerAccountInfoDto> GetOwnerAccountAsync(int id)
        {
            return _apiClient.GetJsonAsync<OwnerAccountInfoDto>("api/platform/tenants/" + id + "/owner-account");
        }

        public Task<OwnerAccountInfoDto> RecoverOwnerAccountAsync(int id, string newEmail, string newPassword)
        {
            return _apiClient.PostJsonAsync<object, OwnerAccountInfoDto>(
                "api/platform/tenants/" + id + "/recover-owner",
                new
                {
                    NewEmail = string.IsNullOrWhiteSpace(newEmail) ? null : newEmail.Trim(),
                    NewPassword = string.IsNullOrWhiteSpace(newPassword) ? null : newPassword
                });
        }
    }
}
