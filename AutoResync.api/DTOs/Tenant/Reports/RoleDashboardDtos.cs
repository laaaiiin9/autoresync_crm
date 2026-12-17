namespace AutoResync.api.DTOs.Tenant.Reports;

public sealed class DashboardKpiCardDto
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Accent { get; set; } = "Primary"; // Primary, Success, Warning, Danger
}

public sealed class DashboardChartItemDto
{
    public string ChartType { get; set; } = "Column"; // Line, Doughnut, Column, Bar
    public BiChartResponseDto Data { get; set; } = new();
}

public sealed class RoleDashboardResponseDto
{
    public string RoleScope { get; set; } = string.Empty;
    public string Title { get; set; } = "Dashboard";
    public string Subtitle { get; set; } = string.Empty;
    public bool CanFilterByBranch { get; set; }
    public IReadOnlyList<DashboardKpiCardDto> Kpis { get; set; } = Array.Empty<DashboardKpiCardDto>();
    public IReadOnlyList<DashboardChartItemDto> Charts { get; set; } = Array.Empty<DashboardChartItemDto>();
}
