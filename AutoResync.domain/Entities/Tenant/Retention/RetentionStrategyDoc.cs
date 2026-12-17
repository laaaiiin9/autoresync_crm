using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Retention;

/// <summary>
/// Documents why management introduced a loyalty or discount retention strategy
/// based on Business Intelligence findings (KPIs, Graphs, or Reports).
/// </summary>
public class RetentionStrategyDoc : SyncableEntity
{
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string StrategyType { get; set; } = "Loyalty Program"; // Loyalty Program | Discount Promotion | Win-back | Follow-up
    public string BiSource { get; set; } = "Graph"; // KPI | Graph | Report
    public string BiFinding { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? LinkedProgramOrPromo { get; set; }
    public string? ExpectedOutcome { get; set; }
    public string Status { get; set; } = "Active"; // Active | Completed | Discontinued
    public string? DocumentedByEmail { get; set; }
}
