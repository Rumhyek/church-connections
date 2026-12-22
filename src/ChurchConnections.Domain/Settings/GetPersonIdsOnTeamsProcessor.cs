using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Finds the Persons on a set of Teams from the rules module's own answers: who each Rule covers and which Needs are open.
/// See <see cref="IGetPersonIdsOnTeamsProcessor"/>.
/// </summary>
/// <param name="snapshots">Loads the church's data in the form the rules module takes.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class GetPersonIdsOnTeamsProcessor(ILoadCareSnapshotProcessor snapshots, TimeProvider time) : IGetPersonIdsOnTeamsProcessor
{
    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> GetAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default)
    {
        var found = new HashSet<int>();
        if (teamIds.Count == 0)
        {
            return found;
        }

        var snapshot = (await snapshots.LoadAsync(cancellationToken)).Snapshot;
        var today = ChurchDay.Today(time);

        // A Person with an open Need on the Team.
        found.UnionWith(CareNeeds.OpenNeeds(snapshot, today).Where(n => teamIds.Contains(n.TeamId)).Select(n => n.PersonId));

        // A Person a Rule of the Team covers, or any Person in a Household that one covers.
        var rulesOfTeams = snapshot.Rules.Where(r => teamIds.Contains(r.TeamId));
        foreach (var rule in rulesOfTeams)
        {
            foreach (var covered in RuleCoverage.GetCovered(snapshot, rule, today))
            {
                if (covered.Subject.Unit == Unit.Household)
                {
                    found.UnionWith(snapshot.Persons.Where(p => p.HouseholdId == covered.Subject.Id && !p.IsDeleted).Select(p => p.Id));
                }
                else
                {
                    found.Add(covered.Subject.Id);
                }
            }
        }

        return found;
    }
}
