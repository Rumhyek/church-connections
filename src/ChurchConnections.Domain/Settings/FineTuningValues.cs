namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The Fine tuning values of a church (ADR 0011): church-wide numbers that shape what the application shows. The
/// defaults and the limits are stated once, here, so a new church, the tests and the rules module's callers all take
/// them from the same place.
/// </summary>
/// <remarks>
/// Held on the <see cref="Church"/> as columns of its own table. The rules module reads no settings; the Service that
/// calls it loads these values and passes them in. A value outside its limit is refused with a message and never
/// adjusted: see <see cref="Validate"/> and <see cref="FineTuningLimits"/>.
/// </remarks>
public sealed record FineTuningValues
{
    /// <summary>The values a church starts with, and what each one returns to when an Admin chooses "Back to the default".</summary>
    public static FineTuningValues Defaults { get; } = new();

    /// <summary>Due soon begins when this share of the Interval remains, as a whole percent. Default a quarter.</summary>
    public int DueSoonSharePercent { get; init; } = 25;

    /// <summary>Due soon never begins less than this many days before the Interval runs out.</summary>
    public int DueSoonFewestDays { get; init; } = 2;

    /// <summary>Due soon never begins more than this many days before the Interval runs out.</summary>
    public int DueSoonMostDays { get; init; } = 30;

    /// <summary>A small set is at most this many Caregivers.</summary>
    public int SmallSetMostCaregivers { get; init; } = 3;

    /// <summary>A Circumstance shows as up for review this many days before its review date.</summary>
    public int CircumstanceReviewLeadDays { get; init; } = 7;

    /// <summary>Insights shows a comparison only from this many Connections with Mood.</summary>
    public int InsightsMinimumConnectionsWithMood { get; init; } = 20;

    /// <summary>
    /// Insights counts a Connection as a little late up to this share of an Interval late, as a whole percent, and
    /// very late beyond it. Default a half.
    /// </summary>
    public int InsightsLittleLatePercent { get; init; } = 50;

    /// <summary>Insights judges Continuity over this many of a Person's last completed Connections under the Rule. Fixed at 3 for now.</summary>
    public int ContinuityWindowConnections { get; init; } = 3;

    /// <summary>Checks every value against its limit.</summary>
    /// <returns>One message per problem, naming the range. Empty when every value is allowed.</returns>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        Check(problems, "Due soon share of the Interval", DueSoonSharePercent, FineTuningLimits.DueSoonSharePercent, "%");
        Check(problems, "Due soon fewest days", DueSoonFewestDays, FineTuningLimits.DueSoonFewestDays, " days");
        Check(problems, "Due soon most days", DueSoonMostDays, FineTuningLimits.DueSoonMostDays, " days");
        Check(problems, "Small set size", SmallSetMostCaregivers, FineTuningLimits.SmallSetMostCaregivers, " Caregivers");
        Check(problems, "Circumstance review lead", CircumstanceReviewLeadDays, FineTuningLimits.CircumstanceReviewLeadDays, " days");
        Check(problems, "Insights minimum Connections with Mood", InsightsMinimumConnectionsWithMood, FineTuningLimits.InsightsMinimumConnectionsWithMood, " Connections");
        Check(problems, "Insights little late share", InsightsLittleLatePercent, FineTuningLimits.InsightsLittleLatePercent, "%");
        Check(problems, "Continuity window", ContinuityWindowConnections, FineTuningLimits.ContinuityWindowConnections, " Connections");

        if (DueSoonFewestDays > DueSoonMostDays)
        {
            problems.Add($"Due soon cannot begin at least {DueSoonFewestDays} days ahead and at most {DueSoonMostDays} days ahead: the fewest days cannot be more than the most.");
        }

        return problems;
    }

    private static void Check(List<string> problems, string name, int value, FineTuningRange range, string unit)
    {
        if (value < range.Lowest || value > range.Highest || (value - range.Lowest) % range.Step != 0)
        {
            var step = range.Step > 1 ? $", in steps of {range.Step}" : string.Empty;
            problems.Add($"{name} must be from {range.Lowest}{unit} to {range.Highest}{unit}{step}. It was {value}.");
        }
    }
}
