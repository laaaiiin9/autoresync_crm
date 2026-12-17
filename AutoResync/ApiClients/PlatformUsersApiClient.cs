using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoResync.Models.Common;
using AutoResync.Models.PlatformUsers;
using AutoResync.Services.Api;

namespace AutoResync.ApiClients
{
    public sealed class PlatformUsersApiClient
    {
        private readonly ApiClient _apiClient;

        public PlatformUsersApiClient(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public Task<PagedResultDto<PlatformUserDto>> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived)
        {
            var parts = new List<string>
            {
                "pageNumber=" + pageNumber,
                "pageSize=" + pageSize,
                "includeArchived=" + (includeArchived ? "true" : "false")
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                parts.Add("search=" + Uri.EscapeDataString(search));
            }

            return _apiClient.GetJsonAsync<PagedResultDto<PlatformUserDto>>("api/platform/users?" + string.Join("&", parts));
        }

        public Task<PlatformUserDto> CreateAsync(CreatePlatformUserRequestDto request)
        {
            return _apiClient.PostJsonAsync<CreatePlatformUserRequestDto, PlatformUserDto>("api/platform/users", request);
        }

        public Task<PlatformUserDto> UpdateAsync(int id, UpdatePlatformUserRequestDto request)
        {
            return _apiClient.PutJsonAsync<UpdatePlatformUserRequestDto, PlatformUserDto>("api/platform/users/" + id, request);
        }

        public Task SoftDeleteAsync(int id)
        {
            return _apiClient.DeleteAsync("api/platform/users/" + id);
        }

        public Task RestoreAsync(int id)
        {
            return _apiClient.PostEmptyAsync("api/platform/users/" + id + "/restore");
        }
    }
}
