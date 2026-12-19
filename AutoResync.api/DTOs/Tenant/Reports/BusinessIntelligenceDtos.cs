namespace AutoResync.api.DTOs.Tenant.Reports;

public sealed class BiFilterQueryDto
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? BranchId { get; set; }
    public string Period { get; set; } = "monthly"; // daily, weekly, monthly, yearly
}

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
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public decimal SecondaryValue { get; set; }
    public double Percentage { get; set; }
}

public sealed class BiRecommendedActionDto
{
    public string ActionKey { get; set; } = string.Empty; // CreateLoyalty, CreateDiscount, OpenRetention, OpenReport, OpenModule
    public string ButtonText { get; set; } = string.Empty;
    public string RecommendationTitle { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string BiBasis { get; set; } = string.Empty;
    public string BiFinding { get; set; } = string.Empty;
    public string ExpectedOutcome { get; set; } = string.Empty;
    public string? SuggestedName { get; set; }
    public string? SuggestedPromoCode { get; set; }
    public string? SuggestedDescription { get; set; }
    public string DiscountType { get; set; } = "Percentage";
    public decimal SuggestedDiscountValue { get; set; } = 10m;
    public decimal? SuggestedMinimumSpend { get; set; }
    public string? TargetCustomerSegment { get; set; }
    public string? TargetServiceCategory { get; set; }
    public decimal SuggestedPointsPerUnit { get; set; } = 0.01m;
    public decimal SuggestedValuePerPoint { get; set; } = 1.00m;
    public int SuggestedMinRedeemPoints { get; set; } = 100;
    public string? TargetModuleOrReport { get; set; }
}

public sealed class BiChartResponseDto
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string PrimarySeriesName { get; set; } = string.Empty;
    public string? SecondarySeriesName { get; set; }
    public bool IsSingleBranchFallback { get; set; }
    public string WhatItRepresents { get; set; } = string.Empty;
    public string CurrentAnalysis { get; set; } = string.Empty;
    public IReadOnlyList<string> Observations { get; set; } = Array.Empty<string>();
    public IReadOnlyList<BiRecommendedActionDto> Recommendations { get; set; } = Array.Empty<BiRecommendedActionDto>();
    public IReadOnlyList<ChartPointDto> Points { get; set; } = Array.Empty<ChartPointDto>();
}

public sealed class ReportKpiItemDto
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Comparison { get; set; } = string.Empty;
    public string Accent { get; set; } = "Primary";
}

public sealed class ReportSubtotalItemDto
{
    public string GroupLabel { get; set; } = string.Empty;
    public int RecordCount { get; set; }
    public decimal SubtotalAmount { get; set; }
    public string ShareDisplay { get; set; } = string.Empty;
}

public sealed class DetailedReportRowDto
{
    public string Col1 { get; set; } = string.Empty;
    public string Col2 { get; set; } = string.Empty;
    public string Col3 { get; set; } = string.Empty;
    public string Col4 { get; set; } = string.Empty;
    public string Col5 { get; set; } = string.Empty;
    public string Col6 { get; set; } = string.Empty;
    public decimal NumericValue { get; set; }
}

public sealed class DetailedReportResponseDto
{
    public string ReportTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string BranchScope { get; set; } = "All Authorized Branches";
    public string GeneratedBy { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string AppliedFiltersSummary { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public IReadOnlyList<ReportKpiItemDto> Kpis { get; set; } = Array.Empty<ReportKpiItemDto>();
    public BiChartResponseDto? Chart { get; set; }
    public IReadOnlyList<ReportSubtotalItemDto> Subtotals { get; set; } = Array.Empty<ReportSubtotalItemDto>();
    public IReadOnlyList<string> TrendsAndObservations { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Headers { get; set; } = Array.Empty<string>();
    public IReadOnlyList<DetailedReportRowDto> Rows { get; set; } = Array.Empty<DetailedReportRowDto>();
    public string SummaryText { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}
