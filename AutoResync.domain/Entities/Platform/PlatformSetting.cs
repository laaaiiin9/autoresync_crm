using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Platform;

public class PlatformSetting : BaseEntity
{
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string? Description { get; set; }
}
