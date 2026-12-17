namespace AutoResync.api.Configuration;

/// <summary>
/// Strongly typed JWT configuration bound from appsettings / environment variables.
/// Populated and enforced in Phase 3 (Authentication and Account Directory).
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Issuer { get; set; } = "AutoResync.Api";
    public string Audience { get; set; } = "AutoResync.Desktop";
    public string SecretKey { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
