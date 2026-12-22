using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Whether each Person or Household a Rule covers is Current, Due soon or Overdue, when it is or was due, and how late.
/// Pure: nothing is stored, so a change to a Rule, a Circumstance or a Connection shows at once. Every page gets its
/// states from here (ADR 0008), through <see cref="TeamCare"/> or the Services built on it.
/// </summary>
public static class RuleStates
{
    /// <summary>
    /// How many days before Due the Due soon window begins: the Fine tuning share of the Interval, rounded up to a whole
    /// day, never fewer days than the Fine tuning minimum and never more than the maximum. Rounding up warns a day early
    /// rather than a day late: a quarter of a 7-day Interval is 1.75 days and counts as 2. By default a quarter of the
    /// Interval, never less than 2 days and never more than 30.
    /// </summary>
    /// <param name="intervalDays">The Rule's Interval in days.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <returns>The length of the window in days.</returns>
    public static int DueSoonWindowDays(int intervalDays, FineTuningValues fineTuning)
    {
        var share = (intervalDays * fineTuning.DueSoonSharePercent + 99) / 100;
        return Math.Min(fineTuning.DueSoonMostDays, Math.Max(fineTuning.DueSoonFewestDays, share));
    }

    /// <summary>
    /// Gets the Connections that count toward a Rule for a Person or Household: completed, not deleted, dated on or
    /// before the day asked about, of an accepted Kind and Reason (no listed Reason means any), with the Person as a
    /// Visitee, or for a Household at least one of its Persons. Who made the Connection and for which Team play no part.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="rule">The Rule.</param>
    /// <param name="subject">The Person or Household.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The Connections, oldest first, ties by identifier.</returns>
    public static IReadOnlyList<ConnectionInput> CountingConnections(CareSnapshot snapshot, RuleInput rule, CareSubject subject, DateOnly today) =>
        CountingConnections(new CareIndex(snapshot), rule, subject, today);

    /// <summary>Gets the state of every Person or Household every Rule covers.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>One state for each Rule and covered Person or Household, Rules in identifier order and subjects in identifier order.</returns>
    public static IReadOnlyList<RuleState> GetStates(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today)
    {
        var index = new CareIndex(snapshot);
        return GetStates(index, fineTuning, today);
    }

    /// <summary>Gets the worst state of each Person across every Rule that covers them or their Household.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The worst state by Person identifier. Overdue is worse than Due soon, which is worse than Current. A Person no Rule covers is absent.</returns>
    public static IReadOnlyDictionary<int, CareState> WorstStateByPerson(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today)
    {
        var index = new CareIndex(snapshot);
        var worst = new Dictionary<int, CareState>();
        foreach (var state in GetStates(index, fineTuning, today))
        {
            var personIds = state.Subject.Unit == Unit.Person
                ? [state.Subject.Id]
                : index.PersonsByHousehold[state.Subject.Id].Select(p => p.Id).ToArray();
            foreach (var personId in personIds)
            {
                if (!worst.TryGetValue(personId, out var existing) || state.State > existing)
                {
                    worst[personId] = state.State;
                }
            }
        }

        return worst;
    }

    internal static IReadOnlyList<RuleState> GetStates(CareIndex index, FineTuningValues fineTuning, DateOnly today) =>
        index.Snapshot.Rules.OrderBy(r => r.Id)
            .SelectMany(rule => RuleCoverage.GetCovered(index, rule, today).Select(covered => StateOf(index, rule, covered, fineTuning, today)))
            .ToList();

    internal static RuleState StateOf(CareIndex index, RuleInput rule, CoveredSubject covered, FineTuningValues fineTuning, DateOnly today)
    {
        var counting = CountingConnections(index, rule, covered.Subject, today);
        var last = counting.Count == 0 ? null : counting[^1];

        // Due is the Interval after Last, or after Covered since when that is later or there is no Last (ADR 0011).
        var from = last is not null && last.Date > covered.CoveredSince ? last.Date : covered.CoveredSince;
        var due = from.AddDays(rule.IntervalDays);
        var daysUntilDue = due.DayNumber - today.DayNumber;
        var window = DueSoonWindowDays(rule.IntervalDays, fineTuning);
        var state = daysUntilDue < 0 ? CareState.Overdue : daysUntilDue <= window ? CareState.DueSoon : CareState.Current;

        return new RuleState(
            rule.Id,
            covered.Subject,
            state,
            due,
            daysUntilDue,
            -(double)daysUntilDue / rule.IntervalDays,
            last is null ? null : new LastCountedConnection(last.Id, last.Date, last.CaregiverId),
            covered.CoveredSince);
    }

    internal static IReadOnlyList<ConnectionInput> CountingConnections(CareIndex index, RuleInput rule, CareSubject subject, DateOnly today) =>
        index.CompletedConnections
            .Where(c => c.Date <= today
                && rule.AcceptedKindIds.Contains(c.KindId)
                && (rule.AcceptedReasonIds.Count == 0 || rule.AcceptedReasonIds.Contains(c.ReasonId))
                && index.Involves(c, subject))
            .ToList();
}
