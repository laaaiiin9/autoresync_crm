using System;
using System.Collections.Generic;
using AutoResync.DTOs.Tenant;

namespace AutoResync.DTOs.Platform
{
    public sealed class PlatformKpiDetailRowDto
    {
        public string Col1 { get; set; }
        public string Col2 { get; set; }
        public string Col3 { get; set; }
        public string Col4 { get; set; }
    }

    public sealed class OwnerAccountInfoDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; }
        public int OwnerUserId { get; set; }
        public string OwnerFullName { get; set; }
        public string CurrentEmail { get; set; }
        public bool IsLockedOut { get; set; }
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
        public List<DashboardChartItemDto> Charts { get; set; }
        public Dictionary<string, List<PlatformKpiDetailRowDto>> KpiDetails { get; set; }
    }

    public sealed class PlatformUserDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName { get { return ((FirstName ?? "") + " " + (LastName ?? "")).Trim(); } }
        public string Email { get; set; }
        public string RoleName { get; set; }
        public string Status { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class SubscriptionPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public decimal MonthlyPrice { get; set; }
        public decimal QuarterlyPrice { get; set; }
        public decimal YearlyPrice { get; set; }
        public int MaxBranches { get; set; }
        public int MaxUsers { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class SubscriptionDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string CompanyName { get; set; }
        public int SubscriptionPlanId { get; set; }
        public string PlanName { get; set; }
        public string BillingPeriod { get; set; }
        public string Status { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal PriceAmount { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class TermsVersionDto
    {
        public int Id { get; set; }
        public string VersionNumber { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public bool IsPublished { get; set; }
        public bool IsArchived { get; set; }
        public int AcceptanceCount { get; set; }
        public bool IsDeleted { get; set; }
        public string StateLabel { get { return IsArchived ? "Archived" : (IsPublished ? "Published" : "Draft"); } }
    }

    public sealed class PlatformSettingDto
    {
        public int Id { get; set; }
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
    }

    public sealed class PlatformAuditLogDto
    {
        public int Id { get; set; }
        public string ActorEmail { get; set; }
        public string Action { get; set; }
        public string EntityName { get; set; }
        public string EntityId { get; set; }
        public string Details { get; set; }
        public DateTime OccurredAt { get; set; }
    }
}
