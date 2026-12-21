using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Proposes who should go. A Suggestion is only ever a proposal: a person confirms or overrides it, and nothing here
/// assigns, ranks or scores a Caregiver. The one figure returned about a Caregiver is a load, a count held in order to
/// balance. Pure.
/// </summary>
/// <remarks>
/// The order of consideration is the concept document's: the Person's Preference, then the Rule's Continuity and who has
/// gone before, then how much each Caregiver already holds. Works on the rows of <see cref="TeamCare"/>.
/// </remarks>
public static class CareSuggestions
{
    /// <summary>
    /// Suggests a Caregiver for each Need, Overdue and Due soon row of a Committee Team that has no one going. Rows are
    /// worked through in list order, so each Suggestion counts toward the load of the Caregiver it names and one Caregiver
    /// is not suggested for every row. A Caregiver who is the Visitee, or in the Household the row is for, is never a
    /// candidate; with no candidate a row gets no Suggestion.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values: the small set size is used here.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="teamId">The Team. A Standing Team gets none.</param>
    /// <returns>The Suggestions, in the order of the Team's rows.</returns>
    public static IReadOnlyList<CareSuggestion> ForTeam(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today, int teamId)
    {
        var index = new CareIndex(snapshot);
        var team = index.TeamsById.GetValueOrDefault(teamId);
        if (team is null || team.Type != TeamType.Committee)
        {
            return [];
        }

        var list = TeamCare.Build(index, fineTuning, today, teamId);
        var rules = snapshot.Rules.ToDictionary(r => r.Id);

        // Load: open Assignments held in this Team, plus Suggestions already made in this pass.
        var load = team.CaregiverIds.ToDictionary(id => id, id => list.Rows.Count(r => r.GoingSource == GoingSource.Assignment && r.GoingCaregiverId == id));

        var suggestions = new List<CareSuggestion>();
        foreach (var row in list.Rows.Where(r => r.Rank != CareRank.Current && r.GoingCaregiverId is null))
        {
            var candidates = Candidates(index, team, row);
            if (candidates.Count == 0)
            {
                continue;
            }

            var loads = candidates.Select(c => new CaregiverLoad(c, load[c])).ToList();
            var (caregiver, reason) = Choose(index, fineTuning, today, team, row, row.RuleId is { } id ? rules[id] : null, candidates, load);
            suggestions.Add(new CareSuggestion(row.Key, caregiver, reason, loads));
            load[caregiver]++;
        }

        return suggestions;
    }

    /// <summary>
    /// Suggests a Caregiver for each Household of a Standing Team that has no Caregiver yet: the Team's Caregiver holding
    /// the fewest Households, the Team's order breaking a tie. The Households are worked through in identifier order and
    /// each Suggestion counts as it goes, so the loads stay even.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="waitingHouseholdIds">The Households waiting for a Caregiver. The caller says which; the module does not decide who is waiting.</param>
    /// <returns>One Suggestion for each Household that has a candidate, keyed <c>household:N</c>.</returns>
    public static IReadOnlyList<CareSuggestion> ForStandingHouseholds(CareSnapshot snapshot, int teamId, IEnumerable<int> waitingHouseholdIds)
    {
        var index = new CareIndex(snapshot);
        var team = index.TeamsById.GetValueOrDefault(teamId);
        if (team is null)
        {
            return [];
        }

        var load = team.CaregiverIds.ToDictionary(
            id => id,
            id => snapshot.StandingAssignments.Count(a => !a.IsDeleted && a.TeamId == teamId && a.CaregiverId == id && a.HouseholdId is not null));

        var suggestions = new List<CareSuggestion>();
        foreach (var householdId in waitingHouseholdIds.Distinct().Order())
        {
            var inHousehold = index.PersonsByHousehold[householdId].Select(p => p.Id).ToHashSet();
            var candidates = team.CaregiverIds.Where(c => !inHousehold.Contains(c)).ToList();
            if (candidates.Count == 0)
            {
                continue;
            }

            var loads = candidates.Select(c => new CaregiverLoad(c, load[c])).ToList();
            var chosen = Lightest(candidates, load, team);
            suggestions.Add(new CareSuggestion($"household:{householdId}", chosen, SuggestionReason.FewestHouseholds, loads));
            load[chosen]++;
        }

        return suggestions;
    }

    private static List<int> Candidates(CareIndex index, TeamInput team, CareRow row)
    {
        var householdId = row.Subject.Unit == Unit.Household ? row.Subject.Id : index.HouseholdOf(row.Subject.Id);
        var excluded = householdId is { } h ? index.PersonsByHousehold[h].Select(p => p.Id).ToHashSet() : [];
        if (row.Subject.Unit == Unit.Person)
        {
            excluded.Add(row.Subject.Id);
        }

        return team.CaregiverIds.Where(c => !excluded.Contains(c)).ToList();
    }

    private static (int CaregiverId, SuggestionReason Reason) Choose(
        CareIndex index, FineTuningValues fineTuning, DateOnly today, TeamInput team, CareRow row, RuleInput? rule,
        List<int> candidates, Dictionary<int, int> load)
    {
        // 1. Preference.
        var personsOfRow = row.Subject.Unit == Unit.Household
            ? index.PersonsByHousehold[row.Subject.Id].Select(p => p.Id).ToHashSet()
            : [row.Subject.Id];
        var preference = index.Snapshot.Preferences.Where(p => personsOfRow.Contains(p.PersonId)).OrderBy(p => p.PersonId).FirstOrDefault();
        if (preference is not null)
        {
            var history = index.CompletedConnections.Where(c => c.Date <= today && index.Involves(c, row.Subject)).ToList();
            switch (preference.Kind)
            {
                case PreferenceKind.NamedCaregiver when preference.NamedCaregiverId is { } named && candidates.Contains(named):
                    return (named, SuggestionReason.NamedPreference);

                case PreferenceKind.FamiliarCaregiver:
                    var familiar = history.LastOrDefault(c => candidates.Contains(c.CaregiverId));
                    if (familiar is not null)
                    {
                        return (familiar.CaregiverId, SuggestionReason.WentLastTimeAndPrefersFamiliar);
                    }

                    break;

                case PreferenceKind.DifferentPeople:
                    var (different, never) = LeastRecent(candidates, history, load, team);
                    return (different, never ? SuggestionReason.HasNotBeenAndPrefersDifferent : SuggestionReason.HasNotBeenRecentlyAndPrefersDifferent);
            }
        }

        // 2. Continuity and history. A Need has no Rule and goes straight to load.
        if (rule is not null)
        {
            var counting = RuleStates.CountingConnections(index, rule, row.Subject, today);
            if (counting.Count > 0)
            {
                var last = counting[^1];
                switch (rule.Continuity)
                {
                    case Continuity.SameCaregiver when candidates.Contains(last.CaregiverId):
                        return (last.CaregiverId, SuggestionReason.WentLastTime);

                    case Continuity.SmallSet:
                        var set = counting.Reverse<ConnectionInput>().Select(c => c.CaregiverId).Where(candidates.Contains)
                            .Distinct().Take(fineTuning.SmallSetMostCaregivers).ToList();
                        if (set.Count > 0)
                        {
                            if (set.Count < 2 && fineTuning.SmallSetMostCaregivers >= 2)
                            {
                                var others = candidates.Where(c => !set.Contains(c)).ToList();
                                if (others.Count > 0)
                                {
                                    return (Lightest(others, load, team), SuggestionReason.TurnInSmallSet);
                                }
                            }

                            return (LeastRecent(set, counting, load, team).CaregiverId, SuggestionReason.TurnInSmallSet);
                        }

                        break;

                    case Continuity.Rotate:
                        var pool = candidates.Where(c => c != last.CaregiverId).ToList();
                        if (pool.Count == 0)
                        {
                            pool = candidates;
                        }

                        var (rotated, rotateNever) = LeastRecent(pool, counting, load, team);
                        return (rotated, rotateNever ? SuggestionReason.HasNotBeen : SuggestionReason.HasNotBeenRecently);
                }
            }
        }

        // 3. Load.
        return (Lightest(candidates, load, team), SuggestionReason.LightestLoad);
    }

    /// <summary>The candidate with the lightest load, the Team's order breaking a tie.</summary>
    private static int Lightest(IEnumerable<int> candidates, Dictionary<int, int> load, TeamInput team) =>
        candidates.OrderBy(c => load[c]).ThenBy(c => team.CaregiverIds.ToList().IndexOf(c)).First();

    /// <summary>
    /// The candidate who has never made one of the Connections, or failing that the one who made theirs longest ago;
    /// lightest load, then the Team's order, breaking a tie.
    /// </summary>
    private static (int CaregiverId, bool NeverBeen) LeastRecent(IEnumerable<int> candidates, IReadOnlyList<ConnectionInput> history, Dictionary<int, int> load, TeamInput team)
    {
        var list = candidates.ToList();
        var lastOf = list.ToDictionary(c => c, c => history.Where(h => h.CaregiverId == c).Select(h => ((DateOnly Date, int Id)?)(h.Date, h.Id)).DefaultIfEmpty(null).Max());
        var never = list.Where(c => lastOf[c] is null).ToList();
        if (never.Count > 0)
        {
            return (Lightest(never, load, team), true);
        }

        var oldest = lastOf.Values.Min()!;
        return (Lightest(list.Where(c => lastOf[c] == oldest), load, team), false);
    }
}
