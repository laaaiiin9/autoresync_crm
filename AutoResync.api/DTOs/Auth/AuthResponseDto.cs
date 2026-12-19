namespace AutoResync.api.DTOs.Auth;

public sealed class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAtUtc { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAtUtc { get; set; }
    public string AccountScope { get; set; } = string.Empty; // "Platform" or "Tenant"
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? TenantId { get; set; }
    public string? CompanyName { get; set; }
    public string? PlanCode { get; set; }
    public string? PlanName { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> AuthorizedBranchIds { get; set; } = Array.Empty<int>();
    public IReadOnlyList<string> AuthorizedNavigationModules { get; set; } = Array.Empty<string>();
    public bool RequiresTermsAcceptance { get; set; }
    public PendingTermsDto? PendingTerms { get; set; }
}

public sealed class PendingTermsDto
{
    public int TermsVersionId { get; set; }
    public string VersionNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public sealed class AcceptTermsRequestDto
{
    public int TermsVersionId { get; set; }
}
