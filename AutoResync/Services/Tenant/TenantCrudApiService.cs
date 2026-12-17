using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Api;

namespace AutoResync.Services.Tenant
{
    /// <summary>
    /// Reusable REST client for standard tenant operational CRUD modules.
    /// </summary>
    public sealed class TenantCrudApiService<TDto>
    {
        private readonly ApiClient _apiClient;
        private readonly string _baseRoute;

        public TenantCrudApiService(ApiClient apiClient, string baseRoute)
        {
            _apiClient = apiClient;
            _baseRoute = baseRoute.TrimEnd('/');
        }

        public Task<PagedResultDto<TDto>> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived,
            Dictionary<string, string> extraParams = null)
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

            if (extraParams != null)
            {
                foreach (KeyValuePair<string, string> kv in extraParams)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Value))
                    {
                        parts.Add(kv.Key + "=" + Uri.EscapeDataString(kv.Value));
                    }
                }
            }

            return _apiClient.GetJsonAsync<PagedResultDto<TDto>>(_baseRoute + "?" + string.Join("&", parts));
        }

        public Task<TDto> CreateAsync(object payload)
        {
            return _apiClient.PostJsonAsync<object, TDto>(_baseRoute, payload);
        }

        public Task<TDto> UpdateAsync(int id, object payload)
        {
            return _apiClient.PutJsonAsync<object, TDto>(_baseRoute + "/" + id, payload);
        }

        public Task SoftDeleteAsync(int id)
        {
            return _apiClient.DeleteAsync(_baseRoute + "/" + id);
        }

        public Task RestoreAsync(int id)
        {
            return _apiClient.PostEmptyAsync(_baseRoute + "/" + id + "/restore");
        }

        public Task PostActionAsync(string relativeSubPath, object payload = null)
        {
            string url = _baseRoute + "/" + relativeSubPath.TrimStart('/');
            if (payload == null)
            {
                return _apiClient.PostEmptyAsync(url);
            }

            return _apiClient.PostJsonAsync<object, object>(url, payload);
        }
    }
}
