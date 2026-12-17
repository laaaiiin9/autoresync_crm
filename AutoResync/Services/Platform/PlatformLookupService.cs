using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoResync.Controls.Modals;
using AutoResync.DTOs.Platform;
using AutoResync.Services.Api;

namespace AutoResync.Services.Platform
{
    public sealed class PlatformLookupService
    {
        private readonly ApiClient _apiClient;

        public PlatformLookupService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<List<LookupItem>> GetTenantsAsync()
        {
            PagedResultDto<TenantListItemDto> page = await _apiClient.GetJsonAsync<PagedResultDto<TenantListItemDto>>(
                "api/platform/tenants?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<TenantListItemDto>())
                .Select(t => new LookupItem
                {
                    Value = t.Id.ToString(),
                    Label = string.Format("{0} ({1})", t.CompanyName, t.CompanyCode)
                }).ToList();
        }

        public async Task<List<LookupItem>> GetSubscriptionPlansAsync()
        {
            PagedResultDto<SubscriptionPlanDto> page = await _apiClient.GetJsonAsync<PagedResultDto<SubscriptionPlanDto>>(
                "api/platform/subscription-plans?pageNumber=1&pageSize=100");
            return (page?.Items ?? new List<SubscriptionPlanDto>())
                .Select(p => new LookupItem
                {
                    Value = p.Id.ToString(),
                    Label = string.Format("{0} ({1}) - \u20B1{2:N0}/mo", p.Name, p.Code, p.MonthlyPrice)
                }).ToList();
        }
    }
}
