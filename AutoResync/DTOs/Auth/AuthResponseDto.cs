using System;
using System.Collections.Generic;

namespace AutoResync.DTOs.Auth
{
    public sealed class AuthResponseDto
    {
        public string AccessToken { get; set; }
        public DateTime AccessTokenExpiresAtUtc { get; set; }
        public string RefreshToken { get; set; }
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
        public string AccountScope { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int? TenantId { get; set; }
        public string CompanyName { get; set; }
        public string PlanCode { get; set; }
        public string PlanName { get; set; }
        public List<string> Roles { get; set; }
        public List<string> Permissions { get; set; }
        public List<int> AuthorizedBranchIds { get; set; }
        public List<string> AuthorizedNavigationModules { get; set; }
        public bool RequiresTermsAcceptance { get; set; }
        public PendingTermsDto PendingTerms { get; set; }
    }

    public sealed class PendingTermsDto
    {
        public int TermsVersionId { get; set; }
        public string VersionNumber { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
    }

    public sealed class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public sealed class AcceptTermsRequestDto
    {
        public int TermsVersionId { get; set; }
    }
}
