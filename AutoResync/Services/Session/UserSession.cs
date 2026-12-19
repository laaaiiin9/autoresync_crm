using System;
using System.Collections.Generic;
using System.Linq;
using AutoResync.DTOs.Auth;

namespace AutoResync.Services.Session
{
    /// <summary>
    /// Holds the authenticated desktop user's session state in memory.
    /// </summary>
    public static class UserSession
    {
        public static bool IsAuthenticated { get; private set; }
        public static bool IsOfflineMode { get; private set; }
        public static string AccessToken { get; private set; }
        public static string RefreshToken { get; private set; }
        public static string AccountScope { get; private set; }
        public static int UserId { get; private set; }
        public static string FullName { get; private set; }
        public static string Email { get; private set; }
        public static int? TenantId { get; private set; }
        public static string CompanyName { get; private set; }
        public static string PlanCode { get; private set; }
        public static string PlanName { get; private set; }
        public static IReadOnlyList<string> Roles { get; private set; } = new List<string>();
        public static IReadOnlyList<string> Permissions { get; private set; } = new List<string>();
        public static IReadOnlyList<int> AuthorizedBranchIds { get; private set; } = new List<int>();
        public static IReadOnlyList<string> AuthorizedNavigationModules { get; private set; } = new List<string>();
        public static bool RequiresTermsAcceptance { get; private set; }
        public static PendingTermsDto PendingTerms { get; private set; }

        public static bool IsPlatformUser =>
            string.Equals(AccountScope, "Platform", StringComparison.OrdinalIgnoreCase);

        public static bool IsStarterPlan =>
            !IsPlatformUser && (string.Equals(PlanCode, "STARTER", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(PlanName) && PlanName.IndexOf("Starter", StringComparison.OrdinalIgnoreCase) >= 0));

        public static bool IsProfessionalPlan =>
            !IsPlatformUser && (string.Equals(PlanCode, "PRO", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(PlanName) && PlanName.IndexOf("Professional", StringComparison.OrdinalIgnoreCase) >= 0));

        public static bool IsEnterprisePlan =>
            IsPlatformUser || string.Equals(PlanCode, "ENTERPRISE", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(PlanName) && PlanName.IndexOf("Enterprise", StringComparison.OrdinalIgnoreCase) >= 0);

        public static bool HasPermission(string permissionCode)
        {
            return Permissions != null &&
                   Permissions.Any(p => string.Equals(p, permissionCode, StringComparison.OrdinalIgnoreCase));
        }

        public static void SetSession(AuthResponseDto response, bool isOfflineMode = false)
        {
            IsAuthenticated = true;
            IsOfflineMode = isOfflineMode;
            AccessToken = response.AccessToken;
            RefreshToken = response.RefreshToken;
            AccountScope = response.AccountScope;
            UserId = response.UserId;
            FullName = response.FullName;
            Email = response.Email;
            TenantId = response.TenantId;
            CompanyName = response.CompanyName;
            PlanCode = response.PlanCode;
            PlanName = response.PlanName;
            Roles = response.Roles ?? new List<string>();
            Permissions = response.Permissions ?? new List<string>();
            AuthorizedBranchIds = response.AuthorizedBranchIds ?? new List<int>();
            AuthorizedNavigationModules = response.AuthorizedNavigationModules ?? new List<string>();
            RequiresTermsAcceptance = response.RequiresTermsAcceptance;
            PendingTerms = response.PendingTerms;
        }

        public static void ClearPendingTerms()
        {
            RequiresTermsAcceptance = false;
            PendingTerms = null;
        }

        public static void Clear()
        {
            IsAuthenticated = false;
            IsOfflineMode = false;
            AccessToken = null;
            RefreshToken = null;
            AccountScope = null;
            UserId = 0;
            FullName = null;
            Email = null;
            TenantId = null;
            CompanyName = null;
            PlanCode = null;
            PlanName = null;
            Roles = new List<string>();
            Permissions = new List<string>();
            AuthorizedBranchIds = new List<int>();
            AuthorizedNavigationModules = new List<string>();
            RequiresTermsAcceptance = false;
            PendingTerms = null;
        }
    }
}
