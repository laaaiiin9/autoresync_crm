using System;
using System.Collections.Generic;

namespace AutoResync.DTOs.Tenant
{
    public sealed class KpiSummaryDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal PreviousPeriodRevenue { get; set; }
        public int TotalRepairJobs { get; set; }
        public int CompletedRepairJobs { get; set; }
        public double RepairCompletionRatePercent { get; set; }
        public double AverageTurnaroundHours { get; set; }
        public decimal OutstandingPayments { get; set; }
        public int NewCustomers { get; set; }
        public int ActiveRepairJobs { get; set; }
    }

    public sealed class ChartPointDto
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public decimal SecondaryValue { get; set; }
        public double Percentage { get; set; }
    }

    public sealed class BiRecommendedActionDto
    {
        public string ActionKey { get; set; }
        public string ButtonText { get; set; }
        public string RecommendationTitle { get; set; }
        public string Rationale { get; set; }
        public string BiBasis { get; set; }
        public string BiFinding { get; set; }
        public string ExpectedOutcome { get; set; }
        public string SuggestedName { get; set; }
        public string SuggestedPromoCode { get; set; }
        public string SuggestedDescription { get; set; }
        public string DiscountType { get; set; }
        public decimal SuggestedDiscountValue { get; set; }
        public decimal? SuggestedMinimumSpend { get; set; }
        public string TargetCustomerSegment { get; set; }
        public string TargetServiceCategory { get; set; }
        public decimal SuggestedPointsPerUnit { get; set; }
        public decimal SuggestedValuePerPoint { get; set; }
        public int SuggestedMinRedeemPoints { get; set; }
        public string TargetModuleOrReport { get; set; }
    }

    public sealed class BiChartResponseDto
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string PrimarySeriesName { get; set; }
        public string SecondarySeriesName { get; set; }
        public bool IsSingleBranchFallback { get; set; }
        public string WhatItRepresents { get; set; }
        public string CurrentAnalysis { get; set; }
        public List<string> Observations { get; set; }
        public List<BiRecommendedActionDto> Recommendations { get; set; }
        public List<ChartPointDto> Points { get; set; }
    }

    public sealed class ReportKpiItemDto
    {
        public string Label { get; set; }
        public string Value { get; set; }
        public string Comparison { get; set; }
        public string Accent { get; set; }
    }

    public sealed class ReportSubtotalItemDto
    {
        public string GroupLabel { get; set; }
        public int RecordCount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public string ShareDisplay { get; set; }
    }

    public sealed class DetailedReportRowDto
    {
        public string Col1 { get; set; }
        public string Col2 { get; set; }
        public string Col3 { get; set; }
        public string Col4 { get; set; }
        public string Col5 { get; set; }
        public string Col6 { get; set; }
        public decimal NumericValue { get; set; }
    }

    public sealed class DetailedReportResponseDto
    {
        public string ReportTitle { get; set; }
        public string Description { get; set; }
        public string CompanyName { get; set; }
        public string BranchScope { get; set; }
        public string GeneratedBy { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string AppliedFiltersSummary { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<ReportKpiItemDto> Kpis { get; set; }
        public BiChartResponseDto Chart { get; set; }
        public List<ReportSubtotalItemDto> Subtotals { get; set; }
        public List<string> TrendsAndObservations { get; set; }
        public List<string> Headers { get; set; }
        public List<DetailedReportRowDto> Rows { get; set; }
        public string SummaryText { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public sealed class DashboardKpiCardDto
    {
        public string Title { get; set; }
        public string Value { get; set; }
        public string Subtitle { get; set; }
        public string Accent { get; set; }
        public string WhatItRepresents { get; set; }
        public string CurrentAnalysis { get; set; }
        public List<string> Observations { get; set; }
        public List<BiRecommendedActionDto> Recommendations { get; set; }
    }

    public sealed class DashboardChartItemDto
    {
        public string ChartType { get; set; }
        public BiChartResponseDto Data { get; set; }
    }

    public sealed class RoleDashboardResponseDto
    {
        public string RoleScope { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public bool CanFilterByBranch { get; set; }
        public List<DashboardKpiCardDto> Kpis { get; set; }
        public List<DashboardChartItemDto> Charts { get; set; }
    }

    public sealed class SimpleRetentionCandidateDto
    {
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string BranchName { get; set; }
        public int CompletedRepairs { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public string BiFinding { get; set; }
        public string SuggestedAction { get; set; }
    }

    public sealed class SimpleRetentionLogDto
    {
        public int Id { get; set; }
        public DateTime OccurredAt { get; set; }
        public string ActorEmail { get; set; }
        public string ActionType { get; set; }
        public string Details { get; set; }
    }
}
