using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoResync.DTOs.Tenant;
using AutoResync.Services.Api;

namespace AutoResync.Services.BusinessIntelligence
{
    public sealed class BiApiService
    {
        private readonly ApiClient _apiClient;

        public BiApiService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        private static string BuildQuery(DateTime start, DateTime end, int? branchId, string period)
        {
            var parts = new List<string>
            {
                "startDate=" + Uri.EscapeDataString(start.ToString("yyyy-MM-dd")),
                "endDate=" + Uri.EscapeDataString(end.ToString("yyyy-MM-dd")),
                "period=" + Uri.EscapeDataString(period ?? "monthly")
            };

            if (branchId.HasValue)
            {
                parts.Add("branchId=" + branchId.Value);
            }

            return "?" + string.Join("&", parts);
        }

        public Task<KpiSummaryDto> GetKpisAsync(DateTime start, DateTime end, int? branchId, string period)
            => _apiClient.GetJsonAsync<KpiSummaryDto>("api/reports/kpis" + BuildQuery(start, end, branchId, period));

        public Task<BiChartResponseDto> GetChartAsync(string chartSlug, DateTime start, DateTime end, int? branchId, string period)
            => _apiClient.GetJsonAsync<BiChartResponseDto>("api/reports/charts/" + chartSlug + BuildQuery(start, end, branchId, period));

        public Task<DetailedReportResponseDto> GetDetailedReportAsync(string reportType, DateTime start, DateTime end, int? branchId)
            => _apiClient.GetJsonAsync<DetailedReportResponseDto>("api/reports/detailed/" + reportType + BuildQuery(start, end, branchId, "monthly"));

        public Task<RoleDashboardResponseDto> GetRoleDashboardAsync(DateTime start, DateTime end, int? branchId, string period)
            => _apiClient.GetJsonAsync<RoleDashboardResponseDto>("api/reports/dashboard" + BuildQuery(start, end, branchId, period));

        public Task<List<SimpleRetentionCandidateDto>> GetRetentionCandidatesAsync(int? branchId)
        {
            string url = branchId.HasValue
                ? "api/reports/retention/candidates?branchId=" + branchId.Value
                : "api/reports/retention/candidates";
            return _apiClient.GetJsonAsync<List<SimpleRetentionCandidateDto>>(url);
        }

        public Task ExecuteRetentionActionAsync(object payload)
            => _apiClient.PostJsonAsync<object, object>("api/reports/retention/actions", payload);

        public Task<List<SimpleRetentionLogDto>> GetRetentionHistoryAsync()
            => _apiClient.GetJsonAsync<List<SimpleRetentionLogDto>>("api/reports/retention/history");
    }
}
