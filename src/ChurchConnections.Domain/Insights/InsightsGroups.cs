using System.Globalization;
using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// Turns a Rule's <see cref="InsightsEntry"/> values into the groups the page compares, and works out the months and the
/// scale they are drawn on. The minimum is applied here: a group below it carries its count and no Lift and no trend, so
/// the page cannot draw a bar it was never sent. Pure.
/// </summary>
internal static class InsightsGroups
{
    /// <summary>The month, and the months before it, that the Arrival trend and Coverage charts span.</summary>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="length">The church's Timeline length in months.</param>
    /// <returns>The months, oldest first, ending with the month of <paramref name="today"/>.</returns>
    public static IReadOnlyList<InsightsMonth> Months(DateOnly today, int length)
    {
        var current = new DateOnly(today.Year, today.Month, 1);
        return Enumerable.Range(0, length)
            .Select(i => current.AddMonths(i - (length - 1)))
            .Select(start => new InsightsMonth(start, start.ToString("MMM", CultureInfo.InvariantCulture)))
            .ToList();
    }

    /// <summary>Builds the three Continuity groups.</summary>
    /// <param name="entries">The Connections.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="months">The months the trend spans.</param>
    /// <returns>Same Caregiver, small set, rotating.</returns>
    public static IReadOnlyList<InsightGroup> Continuity(IReadOnlyList<InsightsEntry> entries, FineTuningValues fineTuning, IReadOnlyList<InsightsMonth> months) =>
    [
        Group(InsightsPattern.SameCaregiver, "Same Caregiver", entries.Where(e => e.Continuity == ExperiencedContinuity.SameCaregiver), fineTuning, months),
        Group(InsightsPattern.SmallSet, "Small set", entries.Where(e => e.Continuity == ExperiencedContinuity.SmallSet), fineTuning, months),
        Group(InsightsPattern.Rotating, "Rotating", entries.Where(e => e.Continuity == ExperiencedContinuity.Rotating), fineTuning, months),
    ];

    /// <summary>Builds the three Interval groups.</summary>
    /// <param name="entries">The Connections.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="months">The months the trend spans.</param>
    /// <returns>On time, a little late, very late.</returns>
    public static IReadOnlyList<InsightGroup> Interval(IReadOnlyList<InsightsEntry> entries, FineTuningValues fineTuning, IReadOnlyList<InsightsMonth> months) =>
    [
        Group(InsightsPattern.OnTime, "On time", entries.Where(e => e.Band == LateBand.OnTime), fineTuning, months),
        Group(InsightsPattern.LittleLate, "A little late", entries.Where(e => e.Band == LateBand.LittleLate), fineTuning, months),
        Group(InsightsPattern.VeryLate, "Very late", entries.Where(e => e.Band == LateBand.VeryLate), fineTuning, months),
    ];

    /// <summary>
    /// The scale both Lift charts share: from zero, or the lowest Lift rounded down to a half face, to at least 1.5 faces,
    /// or the highest Lift rounded up to a half face. Only groups with enough count.
    /// </summary>
    /// <param name="groups">The groups of both charts.</param>
    /// <returns>The scale.</returns>
    public static LiftScale ScaleOf(IEnumerable<InsightGroup> groups)
    {
        var lifts = groups.Where(g => g.Lift is not null).Select(g => g.Lift!.Value).ToList();
        if (lifts.Count == 0)
        {
            return new LiftScale(0, 1.5);
        }

        return new LiftScale(Math.Min(0, Math.Floor(lifts.Min() * 2) / 2), Math.Max(1.5, Math.Ceiling(lifts.Max() * 2) / 2));
    }

    private static InsightGroup Group(
        InsightsPattern pattern, string label, IEnumerable<InsightsEntry> members, FineTuningValues fineTuning, IReadOnlyList<InsightsMonth> months)
    {
        var list = members.ToList();
        if (!InsightsGroupings.MeetsMinimum(list.Count, fineTuning))
        {
            return new InsightGroup(pattern, label, list.Count, false, null, null);
        }

        var byMonth = list.ToLookup(e => new DateOnly(e.Date.Year, e.Date.Month, 1));
        IReadOnlyList<double?> trend = months
            .Select(m => byMonth[m.Start].ToList() is { Count: > 0 } inMonth ? (double?)inMonth.Average(e => e.Mood.Arrival) : null)
            .ToList();
        return new InsightGroup(pattern, label, list.Count, true, list.Average(e => e.Mood.Departure - e.Mood.Arrival), trend);
    }
}
