using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Insights;

/// <summary>How many Persons were Uncovered church-wide in one month. Written once a month and never changed. See <see cref="RuleCoverageCount"/>.</summary>
public class UncoveredCount : IChurchScoped
{
    /// <summary>The row's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The first day of the month counted. One row per church and month.</summary>
    public DateOnly Month { get; set; }

    /// <summary>How many Persons were Uncovered.</summary>
    public int Count { get; set; }
}
