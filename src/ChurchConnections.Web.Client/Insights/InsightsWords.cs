using System.Globalization;
using ChurchConnections.Abstractions.Insights;

namespace ChurchConnections.Web.Client.Insights;

/// <summary>
/// The small pieces of wording and geometry the Insights charts share. The findings themselves are composed in Domain
/// (<see cref="RuleInsights"/>), so this holds only what the page draws: number formats, positions and the labels read
/// by a screen reader.
/// </summary>
public static class InsightsWords
{
    /// <summary>What a group below the minimum says in place of a bar or a line.</summary>
    public const string NotEnoughYet = "Not enough yet";

    /// <summary>The link under the card, and in the message shown when the church has no Rule.</summary>
    public const string OpenInSettings = "Open this Rule in Settings";

    /// <summary>Writes a number with at most two decimals for a CSS length or SVG coordinate.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text, with a full stop for the decimal point whatever the culture.</returns>
    public static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Writes a share of a track as a CSS percentage, held between zero and the whole.</summary>
    /// <param name="fraction">The share, 0 to 1.</param>
    /// <returns>For example <c>42.5%</c>.</returns>
    public static string Percent(double fraction) => Number(Math.Clamp(fraction, 0, 1) * 100) + "%";

    /// <summary>Writes a Lift with its sign and one decimal place, for example "+0.7" or "-1.2".</summary>
    /// <param name="value">The Lift in faces.</param>
    /// <returns>The text.</returns>
    public static string Signed(double value)
    {
        var rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        return (rounded >= 0 ? "+" : "-") + Math.Abs(rounded).ToString("0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>Writes "1 Connection" or "5 Connections".</summary>
    /// <param name="count">How many.</param>
    /// <returns>The text.</returns>
    public static string Connections(int count) => count == 1 ? "1 Connection" : $"{count} Connections";

    /// <summary>Gets the nearest Anchor phrase of a face value, or its number when the church has fewer phrases.</summary>
    /// <param name="face">The face, 1 to 5, possibly between.</param>
    /// <param name="anchors">The five phrases, face 1 first.</param>
    /// <returns>The phrase.</returns>
    public static string Anchor(double face, IReadOnlyList<string> anchors)
    {
        var nearest = (int)Math.Round(Math.Clamp(face, 1, 5), MidpointRounding.AwayFromZero);
        return nearest <= anchors.Count ? anchors[nearest - 1] : nearest.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Spreads the labels at the ends of the lines so no two overlap and none leaves the plot: pushes them down from the
    /// top, then up from the bottom.
    /// </summary>
    /// <param name="ys">Where each line ends, in pixels from the top of the plot.</param>
    /// <param name="gap">The least distance between two labels.</param>
    /// <param name="height">The height of the plot.</param>
    /// <returns>Where each label sits, in the order of <paramref name="ys"/>.</returns>
    public static double[] SpreadLabels(double[] ys, double gap, double height)
    {
        var order = Enumerable.Range(0, ys.Length).OrderBy(i => ys[i]).ToArray();
        var placed = new double[ys.Length];
        var previous = double.NegativeInfinity;
        foreach (var i in order)
        {
            placed[i] = Math.Max(Math.Max(ys[i], gap / 2), previous + gap);
            previous = placed[i];
        }

        var next = double.PositiveInfinity;
        for (var n = order.Length - 1; n >= 0; n--)
        {
            var i = order[n];
            placed[i] = Math.Min(Math.Min(placed[i], height - (gap / 2)), next - gap);
            next = placed[i];
        }

        return placed;
    }

    /// <summary>Splits a series with gaps into the runs of months that have a value, so a line breaks at a gap and is never joined across it.</summary>
    /// <param name="values">One value for each month, or <see langword="null"/> for a gap.</param>
    /// <returns>Each run as month positions and values.</returns>
    public static IReadOnlyList<IReadOnlyList<(int Index, double Value)>> Runs(IReadOnlyList<double?> values)
    {
        var runs = new List<IReadOnlyList<(int Index, double Value)>>();
        List<(int Index, double Value)>? current = null;
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] is { } value)
            {
                current ??= [];
                current.Add((i, value));
            }
            else if (current is not null)
            {
                runs.Add(current);
                current = null;
            }
        }

        if (current is not null)
        {
            runs.Add(current);
        }

        return runs;
    }

    /// <summary>Gets the positions of the month labels under a chart: the first, the middle and the last.</summary>
    /// <param name="months">The months.</param>
    /// <returns>The indexes of the months to label.</returns>
    public static IReadOnlyList<int> LabelledMonths(IReadOnlyList<InsightsMonth> months) =>
        months.Count <= 2 ? Enumerable.Range(0, months.Count).ToList() : [0, (months.Count - 1) / 2, months.Count - 1];

    /// <summary>The label a screen reader gets for a Lift chart: its scale and every group, so the drawing adds nothing the words lack.</summary>
    /// <param name="title">The chart's name, "Continuity" or "Interval".</param>
    /// <param name="groups">The groups.</param>
    /// <param name="scale">The shared scale.</param>
    /// <returns>The text.</returns>
    public static string LiftLabel(string title, IReadOnlyList<InsightGroup> groups, LiftScale scale)
    {
        var parts = groups.Select(g => g.HasEnough
            ? $"{g.Label}: Lift {Signed(g.Lift!.Value)} faces, {Connections(g.ConnectionCount)}"
            : $"{g.Label}: {NotEnoughYet.ToLowerInvariant()}, {Connections(g.ConnectionCount)}");
        return $"{title} Lift, in faces, on a scale from {Signed(scale.Low)} to {Signed(scale.High)} that the other Lift chart shares. {string.Join(". ", parts)}.";
    }

    /// <summary>The label a screen reader gets for an Arrival trend chart: its scale and where each line ends.</summary>
    /// <param name="title">The chart's name.</param>
    /// <param name="groups">The groups.</param>
    /// <param name="months">The months.</param>
    /// <param name="anchors">The Anchor phrases.</param>
    /// <returns>The text.</returns>
    public static string TrendLabel(string title, IReadOnlyList<InsightGroup> groups, IReadOnlyList<InsightsMonth> months, IReadOnlyList<string> anchors)
    {
        var lines = groups.Where(g => g.HasEnough).Select(g =>
        {
            var last = g.ArrivalByMonth!.LastOrDefault(v => v is not null);
            return last is { } end ? $"{g.Label}, {Connections(g.ConnectionCount)}, ending near {Anchor(end, anchors)}" : $"{g.Label}, {Connections(g.ConnectionCount)}";
        }).ToList();
        var scale = $"{title} Arrival trend over {months.Count} months, on the whole scale from 1 {Anchor(1, anchors)} to 5 {Anchor(5, anchors)}, the same scale as the other Arrival trend chart.";
        return lines.Count == 0 ? $"{scale} Not enough yet to draw a line." : $"{scale} Lines: {string.Join("; ", lines)}.";
    }
}
