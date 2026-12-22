using System.Globalization;
using ChurchConnections.Abstractions.Insights;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// Composes the sentence under each chart, so the page can be read aloud without reading a chart and the words are covered
/// by the Service tests. Only groups with enough Connections are ever named in a comparison. The thresholds here (0.15
/// faces, 0.3 faces, 3 points) are phrasing, not policy: they are not Fine tuning values (ADR 0011). Pure.
/// </summary>
internal static class InsightsSentences
{
    /// <summary>Two Lifts within this many faces of each other are "about the same".</summary>
    public const double AboutTheSameLift = 0.15;

    /// <summary>An Arrival that moves by more than this many faces between the start and the end of the span has "risen" or "fallen".</summary>
    public const double TrendChange = 0.3;

    /// <summary>A Coverage percent within this many points of the first month shown is "about the same".</summary>
    public const double AboutTheSamePoints = 3;

    private const string NoUncovered = "Uncovered Persons are counted once a month across the whole church, and this chart will fill in month by month from here.";
    private const string NoCoverage = "Coverage is counted once a month, and this chart will fill in month by month from here.";

    /// <summary>The sentence under a Lift chart.</summary>
    /// <param name="groups">The chart's groups.</param>
    /// <returns>The sentence.</returns>
    public static string Lift(IReadOnlyList<InsightGroup> groups)
    {
        var enough = groups.Where(g => g.HasEnough).ToList();
        if (enough.Count == 0)
        {
            return "None of these has enough Connections yet to show Lift.";
        }

        if (enough.Count == 1)
        {
            return $"Only {enough[0].Label} has enough Connections to show Lift ({Signed(enough[0].Lift!.Value)} faces); nothing to compare it with yet.";
        }

        var ranked = enough.OrderByDescending(g => g.Lift).ToList();
        var high = ranked[0];
        var low = ranked[^1];
        if (high.Lift!.Value - low.Lift!.Value < AboutTheSameLift)
        {
            return $"Lift is about the same for {Join(enough.Select(g => g.Label).ToList())}, near {Signed(enough.Average(g => g.Lift!.Value))} faces.";
        }

        return enough.Count == 2
            ? $"Lift is higher for {high.Label} ({Signed(high.Lift!.Value)} faces) than for {low.Label} ({Signed(low.Lift!.Value)})."
            : $"Lift is highest for {high.Label} ({Signed(high.Lift!.Value)} faces) and lowest for {low.Label} ({Signed(low.Lift!.Value)}).";
    }

    /// <summary>
    /// The sentence under an Arrival trend chart: for each group with enough, whether Arrival rose, fell or held about
    /// level, from the mean of its first three months with Connections to the mean of its last three, then the groups
    /// that were left off.
    /// </summary>
    /// <param name="groups">The chart's groups.</param>
    /// <param name="months">How many months the chart spans.</param>
    /// <param name="anchors">The church's five Mood anchor phrases, face 1 first.</param>
    /// <returns>The sentence.</returns>
    public static string Trend(IReadOnlyList<InsightGroup> groups, int months, IReadOnlyList<string> anchors)
    {
        var enough = groups.Where(g => g.HasEnough).ToList();
        if (enough.Count == 0)
        {
            return "None of these has enough Connections yet to show an Arrival trend.";
        }

        var sentence = $"Over {months} months, Arrival {Join(enough.Select(g => Movement(g, anchors)).ToList())}.";
        var left = groups.Where(g => !g.HasEnough).Select(g => $"{g.Label} ({Count(g.ConnectionCount)})").ToList();
        return left.Count == 0 ? sentence : $"{sentence} Not shown, not enough yet: {Join(left)}.";
    }

    /// <summary>The sentence under the percent Current chart.</summary>
    /// <param name="coverage">One entry for each month.</param>
    /// <param name="counted">The months a count was saved for this Rule, including a month in which it covered no one.</param>
    /// <returns>The sentence.</returns>
    public static string CoveragePercent(IReadOnlyList<CoverageMonth> coverage, IReadOnlySet<DateOnly> counted)
    {
        var withPercent = coverage.Where(c => c.PercentCurrent is not null).ToList();
        if (withPercent.Count == 0)
        {
            return counted.Count == 0 ? NoCoverage : "This Rule covered no one in the months counted so far.";
        }

        var last = withPercent[^1];
        var first = withPercent[0];
        var head = $"{last.PercentCurrent}% of covered Persons were Current in {MonthName(last.Start)}";
        if (withPercent.Count == 1)
        {
            return $"{head}.";
        }

        var change = last.PercentCurrent!.Value - first.PercentCurrent!.Value;
        var tail = Math.Abs(change) < AboutTheSamePoints ? $"about the same as in {MonthName(first.Start)} ({first.PercentCurrent}%)."
            : change > 0 ? $"up from {first.PercentCurrent}% in {MonthName(first.Start)}."
            : $"down from {first.PercentCurrent}% in {MonthName(first.Start)}.";
        return $"{head}, {tail}";
    }

    /// <summary>The sentence under the Uncovered chart.</summary>
    /// <param name="coverage">One entry for each month.</param>
    /// <returns>The sentence.</returns>
    public static string Uncovered(IReadOnlyList<CoverageMonth> coverage)
    {
        var counted = coverage.Where(c => c.UncoveredCount is not null).ToList();
        if (counted.Count == 0)
        {
            return NoUncovered;
        }

        var last = counted[^1];
        var first = counted[0];
        var head = last.UncoveredCount == 1
            ? $"1 Person in the whole church was Uncovered in {MonthName(last.Start)}"
            : $"{last.UncoveredCount} Persons in the whole church were Uncovered in {MonthName(last.Start)}";
        if (counted.Count == 1)
        {
            return $"{head}.";
        }

        var tail = last.UncoveredCount == first.UncoveredCount ? $"the same as in {MonthName(first.Start)}."
            : last.UncoveredCount < first.UncoveredCount ? $"down from {first.UncoveredCount} in {MonthName(first.Start)}."
            : $"up from {first.UncoveredCount} in {MonthName(first.Start)}.";
        return $"{head}, {tail}";
    }

    /// <summary>Writes a Lift with its sign and one decimal place, for example "+0.7" or "-1.2".</summary>
    /// <param name="value">The Lift in faces.</param>
    /// <returns>The text.</returns>
    public static string Signed(double value)
    {
        var rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        return (rounded >= 0 ? "+" : "-") + Math.Abs(rounded).ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string Movement(InsightGroup group, IReadOnlyList<string> anchors)
    {
        var values = group.ArrivalByMonth!.Where(v => v is not null).Select(v => v!.Value).ToList();
        var start = values.Take(3).Average();
        var end = values.TakeLast(3).Average();
        var change = end - start;
        var from = Anchor(start, anchors);
        var to = Anchor(end, anchors);
        var span = from == to ? $"within {to}" : $"{from} to {to}";
        return change > TrendChange ? $"rose for {group.Label} ({span})"
            : change < -TrendChange ? $"fell for {group.Label} ({span})"
            : $"held about level for {group.Label} (around {to})";
    }

    private static string Anchor(double face, IReadOnlyList<string> anchors)
    {
        var nearest = (int)Math.Round(Math.Clamp(face, 1, 5), MidpointRounding.AwayFromZero);
        return nearest <= anchors.Count ? anchors[nearest - 1] : $"face {nearest}";
    }

    private static string Count(int connections) => connections == 1 ? "1 Connection" : $"{connections} Connections";

    private static string MonthName(DateOnly month) => month.ToString("MMMM", CultureInfo.InvariantCulture);

    private static string Join(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1],
    };
}
