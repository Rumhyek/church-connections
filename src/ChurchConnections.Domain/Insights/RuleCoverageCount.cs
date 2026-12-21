using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// How many a Rule covered in one month and how many of those were Current. Written once a month and never changed
/// afterwards; a month with no row is a gap. A history for Insights only, never read to decide whether someone is due
/// (ADR 0011). A retired Rule's rows are kept.
/// </summary>
public class RuleCoverageCount : IChurchScoped
{
    /// <summary>The row's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule.</summary>
    public int RuleId { get; set; }

    /// <summary>The Rule.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The first day of the month counted. One row per Rule and month.</summary>
    public DateOnly Month { get; set; }

    /// <summary>How many the Rule covered.</summary>
    public int CoveredCount { get; set; }

    /// <summary>How many of those were Current.</summary>
    public int CurrentCount { get; set; }
}
