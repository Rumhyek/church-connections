using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Households;

/// <summary>
/// Loads a Standing Team. Which Households its Rules cover, who holds each and when each was last visited come from the
/// rules module (<see cref="StandingHouseholds"/>); this adds only names and addresses. See <see cref="ILoadStandingTeamProcessor"/>.
/// </summary>
/// <param name="authorize">Asks whether the caller may act for the Team.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="contexts">Makes the context that reads names and addresses.</param>
/// <param name="time">The clock.</param>
public sealed class LoadStandingTeamProcessor(
    IAuthorizeActionProcessor authorize,
    ILoadCareSnapshotProcessor snapshots,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    TimeProvider time) : ILoadStandingTeamProcessor
{
    /// <inheritdoc />
    public async Task<StandingTeam> LoadAsync(int teamId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireActForTeamAsync(teamId, cancellationToken);

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var team = loaded.Snapshot.Teams.FirstOrDefault(t => t.Id == teamId);
        if (team is null || team.Type != TeamType.Standing)
        {
            throw new NotAStandingTeamException("The Team is not one of the church's Standing Teams.");
        }

        var rows = StandingHouseholds.Read(loaded.Snapshot, loaded.FineTuning, CareListDay.Today(time), teamId);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teamFacts = await context.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(t => new { t.Name, t.CoordinatorId }).SingleAsync(cancellationToken);

        var householdIds = rows.Select(r => r.HouseholdId).ToList();
        var households = await context.Households.AsNoTracking().Where(h => householdIds.Contains(h.Id)).ToListAsync(cancellationToken);
        var members = await context.Persons.AsNoTracking().Where(p => householdIds.Contains(p.HouseholdId)).OrderBy(p => p.Id).ToListAsync(cancellationToken);
        var firstPersons = members.GroupBy(p => p.HouseholdId).ToDictionary(g => g.Key, g => g.First());

        var personIds = team.CaregiverIds.Concat(rows.Where(r => r.CaregiverId is not null).Select(r => r.CaregiverId!.Value))
            .Concat(teamFacts.CoordinatorId is { } coordinator ? [coordinator] : []).Distinct().ToList();
        var named = await context.Persons.AsNoTracking().Where(p => personIds.Contains(p.Id)).ToListAsync(cancellationToken);
        var names = named.Concat(firstPersons.Values).DistinctBy(p => p.Id).ToDictionary(p => p.Id, p => CareListWording.FullName(p.FirstName, p.LastName));

        var facts = households.ToDictionary(
            h => h.Id,
            h =>
            {
                var first = firstPersons.GetValueOrDefault(h.Id);
                return new HouseholdFacts(
                    h.Id, h.Name, first?.Id, first is null ? string.Empty : CareListWording.FullName(first.FirstName, first.LastName), h.Address,
                    $"{h.Name}\t{first?.FirstName}");
            });

        // A Household the rules module lists but the directory does not know (it was removed) is left out, so no row lacks facts.
        var known = rows.Where(r => facts.ContainsKey(r.HouseholdId)).ToList();
        return new StandingTeam(teamId, teamFacts.Name, teamFacts.CoordinatorId, team.CaregiverIds, known, facts, names);
    }
}
