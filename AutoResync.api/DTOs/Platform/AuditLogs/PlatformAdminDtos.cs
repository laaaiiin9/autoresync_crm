using System.ComponentModel.DataAnnotations;
using AutoResync.api.DTOs.Tenant.Reports;

namespace AutoResync.api.DTOs.Platform.AuditLogs;

public sealed class PlatformAuditLogDto
{
    public int Id { get; set; }
    public int? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime OccurredAt { get; set; }
}

public sealed class PlatformSettingDto
{
    public int Id { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class SavePlatformSettingRequestDto
{
    [Required, MaxLength(150)] public string SettingKey { get; set; } = string.Empty;
    [Required, MaxLength(2000)] public string SettingValue { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Category { get; set; } = "General";
    [MaxLength(500)] public string? Description { get; set; }
}

public sealed class PlatformKpiDetailRowDto
{
    public string Col1 { get; set; } = string.Empty;
    public string Col2 { get; set; } = string.Empty;
    public string Col3 { get; set; } = string.Empty;
    public string Col4 { get; set; } = string.Empty;
}

public sealed class PlatformOverviewDto
{
    public int TotalTenants { get; set; }
    public int ActiveTenants { get; set; }
    public int SuspendedTenants { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int ExpiringSoonSubscriptions { get; set; }
    public decimal TotalSubscriptionRevenue { get; set; }
    public int PlatformUsersCount { get; set; }
    public List<DashboardChartItemDto> Charts { get; set; } = new();
    public Dictionary<string, List<PlatformKpiDetailRowDto>> KpiDetails { get; set; } = new();
}
