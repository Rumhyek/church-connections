namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The key of each Fine tuning entry, in the order the section shows them (ADR 0011). Strings and not an enum because
/// they only name an entry in a request and are never stored.
/// </summary>
/// <remarks>The entries themselves are <see cref="FineTuningEntry"/>, read by <see cref="IGetFineTuningService"/>.</remarks>
public static class FineTuningKeys
{
    /// <summary>When Due soon begins: the share of the Interval and the fewest and most days. Three numbers, saved together.</summary>
    public const string DueSoon = "due-soon";

    /// <summary>The most Caregivers a small set may hold.</summary>
    public const string SmallSet = "small-set";

    /// <summary>How many days before its review date a temporary Circumstance shows as up for review.</summary>
    public const string CircumstanceReview = "circumstance-review";

    /// <summary>The fewest Connections with Mood behind an Insights comparison.</summary>
    public const string InsightsMinimum = "insights-minimum";

    /// <summary>How late, as a share of the Interval, still counts as a little late on Insights.</summary>
    public const string InsightsLate = "insights-late";

    /// <summary>How many of a Person's last completed Connections Insights judges Continuity over. Fixed at 3 for now.</summary>
    public const string ContinuityWindow = "continuity-window";

    /// <summary>Every key, in the order the section shows them.</summary>
    public static IReadOnlyList<string> All { get; } = [DueSoon, SmallSet, CircumstanceReview, InsightsMinimum, InsightsLate, ContinuityWindow];
}
