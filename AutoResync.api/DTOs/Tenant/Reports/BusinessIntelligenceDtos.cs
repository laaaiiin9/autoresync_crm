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

public sealed class BiChartResponseDto
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string PrimarySeriesName { get; set; } = string.Empty;
    public string? SecondarySeriesName { get; set; }
    public bool IsSingleBranchFallback { get; set; }
    public IReadOnlyList<ChartPointDto> Points { get; set; } = Array.Empty<ChartPointDto>();
}

public sealed class DetailedReportRowDto
{
    public string Col1 { get; set; } = string.Empty;
    public string Col2 { get; set; } = string.Empty;
    public string Col3 { get; set; } = string.Empty;
    public string Col4 { get; set; } = string.Empty;
    public string Col5 { get; set; } = string.Empty;
    public decimal NumericValue { get; set; }
}

public sealed class DetailedReportResponseDto
{
    public string ReportTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public IReadOnlyList<string> Headers { get; set; } = Array.Empty<string>();
    public IReadOnlyList<DetailedReportRowDto> Rows { get; set; } = Array.Empty<DetailedReportRowDto>();
    public string SummaryText { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}
