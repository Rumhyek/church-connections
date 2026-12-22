using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>One number of a Fine tuning entry: how to name it, read it from the church's values, and what it may be.</summary>
/// <param name="Label">What the number is, for the form's field.</param>
/// <param name="Subject">How a message names it: "The review lead must be from 0 to 60 days."</param>
/// <param name="Unit">"%", "days", "Caregivers" or "Connections".</param>
/// <param name="Range">The limit, taken from <see cref="FineTuningLimits"/>.</param>
/// <param name="Read">Reads the number from the church's values.</param>
internal sealed record FineTuningNumberDefinition(string Label, string Subject, string Unit, FineTuningRange Range, Func<FineTuningValues, int> Read);

/// <summary>One Fine tuning entry: its numbers, its words, and how to apply proposed numbers to the church's values.</summary>
/// <param name="Key">One of <see cref="FineTuningKeys"/>.</param>
/// <param name="Title">A short name for the entry.</param>
/// <param name="Affects">Where the value shows.</param>
/// <param name="Note">An extra line, or <see langword="null"/>.</param>
/// <param name="CanEdit">Whether an Admin may change it.</param>
/// <param name="Numbers">The numbers, in the order a save takes them.</param>
/// <param name="Sentence">Composes the sentence for a set of values.</param>
/// <param name="Apply">Returns the values with this entry's numbers replaced; the other entries' numbers are left alone.</param>
internal sealed record FineTuningDefinition(
    string Key,
    string Title,
    string Affects,
    string? Note,
    bool CanEdit,
    IReadOnlyList<FineTuningNumberDefinition> Numbers,
    Func<FineTuningValues, string> Sentence,
    Func<FineTuningValues, IReadOnlyList<int>, FineTuningValues> Apply);

/// <summary>
/// The six Fine tuning entries (ADR 0011): their numbers, limits, sentences and the line on what they affect. The one
/// place the sentences are composed, so the section and any other page that states a value (Insights' "How to read this"
/// card) word it the same way. Pure: it reads nothing.
/// </summary>
/// <remarks>
/// Read by <see cref="GetFineTuningService"/>, <see cref="PreviewFineTuningChangeService"/> and <see cref="SaveFineTuningService"/>.
/// The numbers themselves are <see cref="FineTuningValues"/>, with limits in <see cref="FineTuningLimits"/>.
/// </remarks>
internal static class FineTuningDefinitions
{
    /// <summary>Every entry, in the order of <see cref="FineTuningKeys.All"/>.</summary>
    public static IReadOnlyList<FineTuningDefinition> All { get; } =
    [
        new(
            FineTuningKeys.DueSoon, "When Due soon begins",
            "Affects the Care list, My visits, Home and the Care sheet.", null, true,
            [
                new("Share of the Interval", "The share of the Interval", "%", FineTuningLimits.DueSoonSharePercent, v => v.DueSoonSharePercent),
                new("Never less than", "The fewest days", "days", FineTuningLimits.DueSoonFewestDays, v => v.DueSoonFewestDays),
                new("Never more than", "The most days", "days", FineTuningLimits.DueSoonMostDays, v => v.DueSoonMostDays),
            ],
            v => $"Due soon begins when {Share(v.DueSoonSharePercent, "a quarter", "of the Interval")} remains, never less than {Days(v.DueSoonFewestDays)} and never more than {v.DueSoonMostDays}.",
            (v, n) => v with { DueSoonSharePercent = n[0], DueSoonFewestDays = n[1], DueSoonMostDays = n[2] }),

        new(
            FineTuningKeys.SmallSet, "Size of a small set",
            "Affects Suggestions under a Rule that asks for a small set.", null, true,
            [new("Caregivers", "A small set", "Caregivers", FineTuningLimits.SmallSetMostCaregivers, v => v.SmallSetMostCaregivers)],
            v => $"A small set is at most {v.SmallSetMostCaregivers} Caregivers.",
            (v, n) => v with { SmallSetMostCaregivers = n[0] }),

        new(
            FineTuningKeys.CircumstanceReview, "When a Circumstance is up for review",
            "Affects Home and the Person page.", null, true,
            [new("Days before the review date", "The review lead", "days", FineTuningLimits.CircumstanceReviewLeadDays, v => v.CircumstanceReviewLeadDays)],
            v => $"A Circumstance shows as up for review {(v.CircumstanceReviewLeadDays == 0 ? "on its review date" : $"{Days(v.CircumstanceReviewLeadDays)} before its review date")}.",
            (v, n) => v with { CircumstanceReviewLeadDays = n[0] }),

        new(
            FineTuningKeys.InsightsMinimum, "Fewest Connections behind a comparison",
            "Affects Insights.", null, true,
            [new("Connections with Mood", "The Insights minimum", "Connections", FineTuningLimits.InsightsMinimumConnectionsWithMood, v => v.InsightsMinimumConnectionsWithMood)],
            v => $"Insights shows a comparison only from {v.InsightsMinimumConnectionsWithMood} Connections with Mood.",
            (v, n) => v with { InsightsMinimumConnectionsWithMood = n[0] }),

        new(
            FineTuningKeys.InsightsLate, "What counts as a little late",
            "Affects Insights.", null, true,
            [new("Share of the Interval", "The little late share", "%", FineTuningLimits.InsightsLittleLatePercent, v => v.InsightsLittleLatePercent)],
            v => $"Insights counts a Connection as a little late when it is up to {Share(v.InsightsLittleLatePercent, null, "of an Interval", "half an Interval")} late, and very late beyond that.",
            (v, n) => v with { InsightsLittleLatePercent = n[0] }),

        new(
            FineTuningKeys.ContinuityWindow, "How Continuity is judged",
            "Affects Insights.", "Fixed at 3 for now.", false,
            [new("Completed Connections", "The Continuity window", "Connections", FineTuningLimits.ContinuityWindowConnections, v => v.ContinuityWindowConnections)],
            v => $"Insights judges Continuity over a Person's last {v.ContinuityWindowConnections} completed Connections under the Rule: one Caregiver is same Caregiver, two or three with someone repeating is small set, all different is rotating.",
            (v, n) => v with { ContinuityWindowConnections = n[0] }),
    ];

    /// <summary>Finds an entry by key.</summary>
    /// <param name="key">A value of <see cref="FineTuningKeys"/>.</param>
    /// <returns>The definition, or <see langword="null"/> for a key that names none.</returns>
    public static FineTuningDefinition? Find(string key) => All.FirstOrDefault(d => d.Key == key);

    /// <summary>Makes the entry the section shows, for the church's values.</summary>
    /// <param name="definition">The entry.</param>
    /// <param name="values">The church's values.</param>
    /// <returns>The entry.</returns>
    public static FineTuningEntry ToEntry(FineTuningDefinition definition, FineTuningValues values) => new(
        definition.Key,
        definition.Title,
        definition.Numbers.Select(n => ToNumber(n, n.Read(values))).ToList(),
        definition.CanEdit,
        IsChanged(definition, values),
        definition.Sentence(values),
        definition.Sentence(FineTuningValues.Defaults),
        definition.Affects,
        definition.Note);

    /// <summary>Whether any number of the entry differs from its default.</summary>
    /// <param name="definition">The entry.</param>
    /// <param name="values">The church's values.</param>
    /// <returns><see langword="true"/> when the church has changed it.</returns>
    public static bool IsChanged(FineTuningDefinition definition, FineTuningValues values) =>
        definition.Numbers.Any(n => n.Read(values) != n.Read(FineTuningValues.Defaults));

    /// <summary>
    /// Checks proposed numbers. A number outside its limit is a problem that names the range, never adjusted. The
    /// Continuity window refuses any save, since it is fixed for now.
    /// </summary>
    /// <param name="definition">The entry.</param>
    /// <param name="numbers">The proposed numbers.</param>
    /// <returns>One message per problem. Empty when the numbers can be saved.</returns>
    public static IReadOnlyList<string> Problems(FineTuningDefinition definition, IReadOnlyList<int> numbers)
    {
        if (!definition.CanEdit)
        {
            return ["The Continuity window is fixed at 3 for now."];
        }

        if (numbers.Count != definition.Numbers.Count)
        {
            return [$"This value takes {definition.Numbers.Count} number{(definition.Numbers.Count == 1 ? "" : "s")}."];
        }

        var problems = new List<string>();
        for (var i = 0; i < numbers.Count; i++)
        {
            var number = definition.Numbers[i];
            var range = number.Range;
            if (numbers[i] < range.Lowest || numbers[i] > range.Highest || (numbers[i] - range.Lowest) % range.Step != 0)
            {
                problems.Add($"{number.Subject} must be from {ToNumber(number, numbers[i]).RangeText}.");
            }
        }

        if (problems.Count == 0 && definition.Key == FineTuningKeys.DueSoon && numbers[1] > numbers[2])
        {
            problems.Add("The fewest days cannot be more than the most days.");
        }

        return problems;
    }

    /// <summary>
    /// A reminder to show beside the form for some proposed numbers: lowering the Insights minimum makes comparisons
    /// that small numbers mislead.
    /// </summary>
    /// <param name="definition">The entry.</param>
    /// <param name="numbers">The proposed numbers, already checked.</param>
    /// <returns>The reminder, or <see langword="null"/>.</returns>
    public static string? Caution(FineTuningDefinition definition, IReadOnlyList<int> numbers) =>
        definition.Key == FineTuningKeys.InsightsMinimum && numbers[0] < FineTuningValues.Defaults.InsightsMinimumConnectionsWithMood
            ? $"Small numbers mislead. The default is {FineTuningValues.Defaults.InsightsMinimumConnectionsWithMood} Connections with Mood."
            : null;

    private static FineTuningNumber ToNumber(FineTuningNumberDefinition n, int current)
    {
        var range = n.Range;
        var defaultValue = n.Read(FineTuningValues.Defaults);
        var steps = range.Step > 1 ? $", in steps of {range.Step}" : "";
        return new(
            n.Label, n.Unit, range.Lowest, range.Highest, range.Step, defaultValue, current,
            $"{(n.Unit == "%" ? $"{range.Lowest}%" : $"{range.Lowest}")} to {WithUnit(n, range.Highest)}{steps}",
            WithUnit(n, defaultValue));
    }

    // A number with its unit: "25%" or "30 days".
    private static string WithUnit(FineTuningNumberDefinition n, int value) => n.Unit == "%" ? $"{value}%" : $"{value} {n.Unit}";

    private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";

    // 25% reads "a quarter of the Interval" and 50% "half the Interval" only where the docs word them so; any other share is a percent.
    private static string Share(int percent, string? quarter, string ofWhat, string? half = null) => percent switch
    {
        25 when quarter is not null => $"{quarter} {ofWhat}",
        50 when half is not null => half,
        _ => $"{percent}% {ofWhat}",
    };
}
