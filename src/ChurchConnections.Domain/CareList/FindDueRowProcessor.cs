using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.CareList;

/// <summary>Finds a Committee Team's due row from the rules module. See <see cref="IFindDueRowProcessor"/>.</summary>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class FindDueRowProcessor(ILoadCareSnapshotProcessor snapshots, TimeProvider time) : IFindDueRowProcessor
{
    /// <inheritdoc />
    public async Task<DueRowFound> FindAsync(int teamId, CareRowTarget target, CancellationToken cancellationToken = default)
    {
        var onlyRule = target.RuleId is not null && target.NeedId is null && (target.PersonId is null) != (target.HouseholdId is null);
        var onlyNeed = target.NeedId is not null && target.RuleId is null && target.PersonId is null && target.HouseholdId is null;
        if (!onlyRule && !onlyNeed)
        {
            throw new ArgumentException("A row is a Need, or a Rule with one Person or one Household.", nameof(target));
        }

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var team = loaded.Snapshot.Teams.FirstOrDefault(t => t.Id == teamId);
        if (team is null || team.Type != TeamType.Committee)
        {
            throw new ArgumentException("The Team is not one of the church's Committee Teams.", nameof(teamId));
        }

        var list = TeamCare.Build(loaded.Snapshot, loaded.FineTuning, ChurchDay.Today(time), teamId);
        var row = list.Rows.FirstOrDefault(r => r.Rank != CareRank.Current && Matches(r, target));
        return row is null
            ? throw new ArgumentException("That row is not a due row of the Team's Care list.", nameof(target))
            : new DueRowFound(row, team.CaregiverIds);
    }

    private static bool Matches(CareRow row, CareRowTarget target) =>
        target.NeedId is not null
            ? row.NeedId == target.NeedId
            : row.RuleId == target.RuleId
              && (target.PersonId is { } person
                  ? row.Subject == CareSubject.OfPerson(person)
                  : row.Subject == CareSubject.OfHousehold(target.HouseholdId!.Value));
}
