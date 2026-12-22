using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// A Team's Care list: one row per open Need and one row per Rule of the Team and Person or Household it covers, in the
/// order the list shows them, with who is going on each and the counts Home and the Team chooser show. Pure.
/// </summary>
/// <remarks>
/// Order: Needs, longest waiting first; Overdue, greatest Lateness first; Due soon, greatest Lateness first; Current,
/// soonest Due first. Ties are broken by Due and then by identifiers, so two reads never differ. Suggestions for the rows
/// with no one going are in <see cref="CareSuggestions"/>, which takes the same list.
/// </remarks>
public static class TeamCare
{
    /// <summary>Builds a Team's rows and counts.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="teamId">The Team.</param>
    /// <returns>The Team's rows, all four ranks, and counts.</returns>
    public static TeamCareList Build(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today, int teamId) =>
        Build(new CareIndex(snapshot), fineTuning, today, teamId);

    internal static TeamCareList Build(CareIndex index, FineTuningValues fineTuning, DateOnly today, int teamId)
    {
        var snapshot = index.Snapshot;
        var team = index.TeamsById.GetValueOrDefault(teamId);
        var teamType = team?.Type ?? TeamType.Committee;
        var rules = snapshot.Rules.Where(r => r.TeamId == teamId).ToDictionary(r => r.Id);

        var rows = new List<CareRow>();
        foreach (var need in CareNeeds.OpenNeeds(snapshot, today).Where(n => n.TeamId == teamId))
        {
            var (going, source) = GoingForNeed(index, teamType, teamId, need);
            rows.Add(new CareRow(teamId, CareRank.Need, null, need.Id, CareSubject.OfPerson(need.PersonId), null, need.RaisedOn, going, source));
        }

        foreach (var rule in rules.Values.OrderBy(r => r.Id))
        {
            foreach (var covered in RuleCoverage.GetCovered(index, rule, today))
            {
                var state = RuleStates.StateOf(index, rule, covered, fineTuning, today);
                var rank = state.State switch { CareState.Overdue => CareRank.Overdue, CareState.DueSoon => CareRank.DueSoon, _ => CareRank.Current };
                var (going, source) = GoingForRule(index, teamType, teamId, rule, state, today);
                rows.Add(new CareRow(teamId, rank, rule.Id, null, covered.Subject, state, null, going, source));
            }
        }

        var ordered = rows
            .OrderBy(r => r.Rank)
            .ThenBy(r => r.Rank == CareRank.Need ? r.NeedRaisedOn : null)
            .ThenByDescending(r => r.Rank is CareRank.Overdue or CareRank.DueSoon ? r.State!.Lateness : 0)
            .ThenBy(r => r.State?.Due)
            .ThenBy(r => r.RuleId ?? 0)
            .ThenBy(r => r.Subject.Unit)
            .ThenBy(r => r.Subject.Id)
            .ThenBy(r => r.NeedId ?? 0)
            .ToList();

        var waiting = ordered.Where(r => r.Rank != CareRank.Current && r.GoingCaregiverId is null).Count();
        return new TeamCareList(
            teamId,
            ordered,
            ordered.Count(r => r.Rank == CareRank.Need),
            ordered.Count(r => r.Rank == CareRank.Overdue),
            ordered.Count(r => r.Rank == CareRank.DueSoon),
            ordered.Count(r => r.Rank == CareRank.Current),
            waiting);
    }

    private static (int? CaregiverId, GoingSource Source) GoingForNeed(CareIndex index, TeamType teamType, int teamId, NeedInput need)
    {
        if (teamType == TeamType.Standing)
        {
            return StandingFor(index, teamId, need.PersonId);
        }

        // An Assignment for a Need is open while it is not deleted and the Need is open: the Need is in the list only while open.
        var assignment = index.Snapshot.Assignments
            .Where(a => !a.IsDeleted && a.NeedId == need.Id)
            .OrderByDescending(a => a.MadeOn).ThenByDescending(a => a.Id)
            .FirstOrDefault();
        return assignment is null ? (null, GoingSource.NoOne) : (assignment.CaregiverId, GoingSource.Assignment);
    }

    private static (int? CaregiverId, GoingSource Source) GoingForRule(CareIndex index, TeamType teamType, int teamId, RuleInput rule, RuleState state, DateOnly today)
    {
        if (teamType == TeamType.Standing)
        {
            return state.Subject.Unit == Unit.Household
                ? Standing(index, teamId, a => a.HouseholdId == state.Subject.Id && a.PersonId is null)
                : StandingFor(index, teamId, state.Subject.Id);
        }

        // Open while not deleted and no counting Connection has been made since: made after the row's Last. A Connection
        // dated the same day as the Assignment counts as made since it, so it closes it.
        var assignment = index.Snapshot.Assignments
            .Where(a => !a.IsDeleted && a.RuleId == rule.Id && a.MadeOn <= today
                && (state.Subject.Unit == Unit.Person ? a.PersonId == state.Subject.Id : a.HouseholdId == state.Subject.Id)
                && (state.Last is null || a.MadeOn > state.Last.Date))
            .OrderByDescending(a => a.MadeOn).ThenByDescending(a => a.Id)
            .FirstOrDefault();
        return assignment is null ? (null, GoingSource.NoOne) : (assignment.CaregiverId, GoingSource.Assignment);
    }

    /// <summary>A Person's Caregiver in a Standing Team: their own Standing assignment, otherwise their Household's.</summary>
    internal static (int? CaregiverId, GoingSource Source) StandingFor(CareIndex index, int teamId, int personId)
    {
        var own = Standing(index, teamId, a => a.PersonId == personId);
        if (own.CaregiverId is not null)
        {
            return own;
        }

        var household = index.HouseholdOf(personId);
        return household is null ? (null, GoingSource.NoOne) : Standing(index, teamId, a => a.HouseholdId == household && a.PersonId is null);
    }

    private static (int? CaregiverId, GoingSource Source) Standing(CareIndex index, int teamId, Func<StandingAssignmentInput, bool> matches)
    {
        var found = index.Snapshot.StandingAssignments
            .Where(a => !a.IsDeleted && a.TeamId == teamId && matches(a))
            .OrderByDescending(a => a.Id)
            .FirstOrDefault();
        return found is null ? (null, GoingSource.NoOne) : (found.CaregiverId, GoingSource.StandingAssignment);
    }
}
