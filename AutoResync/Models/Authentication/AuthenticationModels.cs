using System;
using System.Collections.Generic;

namespace AutoResync.Models.Authentication
{
    public sealed class LoginRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }

    public sealed class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public sealed class AcceptTermsRequestDto
    {
        public int TermsVersionId { get; set; }
    }

    public sealed class PendingTermsDto
    {
        public int TermsVersionId { get; set; }
        public string VersionNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    public sealed class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAtUtc { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
        public string AccountScope { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? TenantId { get; set; }
        public string CompanyName { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public List<string> Permissions { get; set; } = new List<string>();
        public List<int> AuthorizedBranchIds { get; set; } = new List<int>();
        public List<string> AuthorizedNavigationModules { get; set; } = new List<string>();
        public bool RequiresTermsAcceptance { get; set; }
        public PendingTermsDto PendingTerms { get; set; }
    }
}
