using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Api;
#if NET
using AutoResync.Services.Local;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
#endif

namespace AutoResync.Services.Tenant
{
    /// <summary>
    /// Centralized local-first CRUD service for tenant operational modules.
    /// Reads and writes Local SQL Server (LocalDbContext + SyncOutbox) first on .NET 10,
    /// falling back to the REST API for unsupported routes or .NET Framework 4.8.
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

        public async Task<PagedResultDto<TDto>> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string search,
            bool includeArchived,
            Dictionary<string, string> extraParams = null)
        {
#if NET
            if (LocalTenantModuleService.SupportsRoute(_baseRoute))
            {
                PagedResultDto<TDto> local = await LocalTenantModuleService.TryGetPagedAsync<TDto>(
                    _baseRoute, pageNumber, pageSize, search, includeArchived, extraParams);
                if (local != null)
                {
                    return local;
                }
            }
#endif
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

            return await _apiClient.GetJsonAsync<PagedResultDto<TDto>>(_baseRoute + "?" + string.Join("&", parts));
        }

        public async Task<TDto> CreateAsync(object payload)
        {
#if NET
            if (LocalTenantModuleService.SupportsRoute(_baseRoute))
            {
                var local = await LocalTenantModuleService.TryCreateAsync<TDto>(_baseRoute, payload);
                if (local.Handled)
                {
                    return local.Result;
                }
            }
#endif
            return await _apiClient.PostJsonAsync<object, TDto>(_baseRoute, payload);
        }

        public Task<TDto> UpdateAsync(int id, object payload)
        {
            return _apiClient.PutJsonAsync<object, TDto>(_baseRoute + "/" + id, payload);
        }

        public async Task SoftDeleteAsync(int id)
        {
#if NET
            if (LocalTenantModuleService.SupportsRoute(_baseRoute)
                && await LocalTenantModuleService.TrySoftDeleteOrRestoreAsync(_baseRoute, id, isRestore: false))
            {
                return;
            }
#endif
            await _apiClient.DeleteAsync(_baseRoute + "/" + id);
        }

        public async Task RestoreAsync(int id)
        {
#if NET
            if (LocalTenantModuleService.SupportsRoute(_baseRoute)
                && await LocalTenantModuleService.TrySoftDeleteOrRestoreAsync(_baseRoute, id, isRestore: true))
            {
                return;
            }
#endif
            await _apiClient.PostEmptyAsync(_baseRoute + "/" + id + "/restore");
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
