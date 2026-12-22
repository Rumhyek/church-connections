using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Insights;

/// <summary>The two Mood faces of one Connection that has both.</summary>
/// <param name="Arrival">The Arrival face, 1 to 5.</param>
/// <param name="Departure">The Departure face, 1 to 5.</param>
internal sealed record MoodFaces(int Arrival, int Departure);

/// <summary>
/// One Connection with Mood that counts toward a Rule, with the two groups it belongs to. It carries no Caregiver and no
/// Person, so nothing built from it can name one (ADR 0005).
/// </summary>
/// <param name="Date">The day it happened.</param>
/// <param name="Mood">Its faces.</param>
/// <param name="Continuity">The pattern of Continuity as it stood when the Connection was made.</param>
/// <param name="Band">How late it was.</param>
internal sealed record InsightsEntry(DateOnly Date, MoodFaces Mood, ExperiencedContinuity Continuity, LateBand Band);

/// <summary>
/// Finds the Connections Insights compares for a Rule and puts each in its two groups, using the rules module's
/// definitions of counting, Continuity and lateness so Insights and the Care list never disagree. Pure.
/// </summary>
internal static class InsightsEntries
{
    /// <summary>
    /// Finds the Connections that count toward a Rule for someone it covers today, that have both faces and fall inside
    /// the span. A Connection counts once, even when it was made to several covered Persons: it is placed by the first
    /// covered Person or Household it counts for.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="rule">The Rule.</param>
    /// <param name="mood">The faces of every Connection that has both, by Connection.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="spanStart">The first day counted. Connections before it are left out.</param>
    /// <returns>One entry for each Connection.</returns>
    public static IReadOnlyList<InsightsEntry> For(
        CareSnapshot snapshot, FineTuningValues fineTuning, RuleInput rule, IReadOnlyDictionary<int, MoodFaces> mood, DateOnly today, DateOnly spanStart)
    {
        var index = new CareIndex(snapshot);
        var entries = new Dictionary<int, InsightsEntry>();
        foreach (var covered in RuleCoverage.GetCovered(index, rule, today))
        {
            var wanted = RuleStates.CountingConnections(index, rule, covered.Subject, today)
                .Where(c => c.Date >= spanStart && mood.ContainsKey(c.Id) && !entries.ContainsKey(c.Id))
                .ToList();
            if (wanted.Count == 0)
            {
                continue;
            }

            var bands = InsightsGroupings.LateBands(index, fineTuning, rule, covered.Subject, today).ToDictionary(b => b.ConnectionId, b => b.Band);
            foreach (var connection in wanted)
            {
                if (InsightsGroupings.ExperiencedContinuityOf(index, fineTuning, rule, covered.Subject, connection.Date) is { } pattern)
                {
                    entries[connection.Id] = new InsightsEntry(connection.Date, mood[connection.Id], pattern, bands[connection.Id]);
                }
            }
        }

        return entries.Values.ToList();
    }
}
