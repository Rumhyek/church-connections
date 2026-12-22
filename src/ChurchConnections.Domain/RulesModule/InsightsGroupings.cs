using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// The two groupings Insights needs, worked out from the same definition of a counting Connection as the states, so
/// Insights and the Care list never disagree. They return a group. They compute no Mood figure, apply no minimum count
/// and word nothing, and never name or compare Caregivers.
/// </summary>
/// <remarks>
/// Past Membership statuses and past Rule wordings cannot be replayed (ADR 0011), so both use the Rule's Interval and
/// coverage as they are now.
/// </remarks>
public static class InsightsGroupings
{
    /// <summary>
    /// Gets the pattern of Continuity a Person or Household actually experienced under a Rule: take their last few
    /// counting Connections on or before a date, as many as the Fine tuning window says (3 by default). One Caregiver for
    /// all of them is <see cref="ExperiencedContinuity.SameCaregiver"/>, a different Caregiver for each is
    /// <see cref="ExperiencedContinuity.Rotating"/>, anything else is <see cref="ExperiencedContinuity.SmallSet"/>.
    /// Independent of the Rule's own Continuity and of any Preference. When fewer Connections exist than the window asks
    /// for, it judges the ones there are: a single Connection is same Caregiver, and two by different Caregivers are
    /// rotating, because no one repeats.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values: the window is used here.</param>
    /// <param name="rule">The Rule.</param>
    /// <param name="subject">The Person or Household.</param>
    /// <param name="asOf">The date to look back from, inclusive.</param>
    /// <returns>The pattern, or <see langword="null"/> when there is no counting Connection on or before the date.</returns>
    public static ExperiencedContinuity? ExperiencedContinuityOf(CareSnapshot snapshot, FineTuningValues fineTuning, RuleInput rule, CareSubject subject, DateOnly asOf) =>
        ExperiencedContinuityOf(new CareIndex(snapshot), fineTuning, rule, subject, asOf);

    /// <summary>
    /// Says whether a count of Connections with Mood is enough for Insights to show a comparison: at least the Fine tuning
    /// minimum (20 by default). Insights shows "Not enough yet" and the count for a group below it.
    /// </summary>
    /// <param name="connectionsWithMood">How many Connections with Mood the group rests on.</param>
    /// <param name="fineTuning">The church's Fine tuning values: the minimum is used here.</param>
    /// <returns><see langword="true"/> when the group may be drawn.</returns>
    public static bool MeetsMinimum(int connectionsWithMood, FineTuningValues fineTuning) =>
        connectionsWithMood >= fineTuning.InsightsMinimumConnectionsWithMood;

    internal static ExperiencedContinuity? ExperiencedContinuityOf(CareIndex index, FineTuningValues fineTuning, RuleInput rule, CareSubject subject, DateOnly asOf)
    {
        var counting = RuleStates.CountingConnections(index, rule, subject, asOf);
        if (counting.Count == 0)
        {
            return null;
        }

        var taken = Math.Min(fineTuning.ContinuityWindowConnections, counting.Count);
        var distinct = counting.Skip(counting.Count - taken).Select(c => c.CaregiverId).Distinct().Count();
        return distinct == 1 ? ExperiencedContinuity.SameCaregiver
            : distinct == taken ? ExperiencedContinuity.Rotating
            : ExperiencedContinuity.SmallSet;
    }

    /// <summary>
    /// Gets how late each counting Connection of a Person or Household was, against the Due date that stood just before
    /// it was made: the Interval after the previous counting Connection, or after Covered since when that is later or
    /// there is no previous one. Made on or before that date is on time; up to the Fine tuning share of the Interval
    /// after it (half by default, exactly half included) is a little late; beyond that is very late. Worked in whole days,
    /// with no rounding that could move a Connection across the boundary.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values: the late share is used here.</param>
    /// <param name="rule">The Rule.</param>
    /// <param name="subject">The Person or Household.</param>
    /// <param name="today">The day to treat as today. Covered since is taken as of today, and as of the Connection when the Rule does not cover them now (for example an ended Circumstance).</param>
    /// <returns>One result for each counting Connection dated on or before today, oldest first.</returns>
    public static IReadOnlyList<ConnectionLateness> LateBands(CareSnapshot snapshot, FineTuningValues fineTuning, RuleInput rule, CareSubject subject, DateOnly today) =>
        LateBands(new CareIndex(snapshot), fineTuning, rule, subject, today);

    internal static IReadOnlyList<ConnectionLateness> LateBands(CareIndex index, FineTuningValues fineTuning, RuleInput rule, CareSubject subject, DateOnly today)
    {
        var counting = RuleStates.CountingConnections(index, rule, subject, today);
        var nowSince = SinceOn(index, rule, subject, today);

        var results = new List<ConnectionLateness>();
        DateOnly? previous = null;
        foreach (var connection in counting)
        {
            var since = nowSince ?? SinceOn(index, rule, subject, connection.Date) ?? rule.TookEffectOn;
            var from = previous is { } p && p > since ? p : since;
            var due = from.AddDays(rule.IntervalDays);
            var daysLate = Math.Max(0, connection.Date.DayNumber - due.DayNumber);
            var band = daysLate == 0 ? LateBand.OnTime
                : daysLate * 100 <= fineTuning.InsightsLittleLatePercent * rule.IntervalDays ? LateBand.LittleLate
                : LateBand.VeryLate;
            results.Add(new ConnectionLateness(connection.Id, band, due, daysLate));
            previous = connection.Date;
        }

        return results;
    }

    private static DateOnly? SinceOn(CareIndex index, RuleInput rule, CareSubject subject, DateOnly day) =>
        RuleCoverage.GetCovered(index, rule, day).Where(c => c.Subject == subject).Select(c => (DateOnly?)c.CoveredSince).FirstOrDefault();
}
