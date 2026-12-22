using ChurchConnections.Abstractions.Households;

namespace ChurchConnections.Domain.Households;

/// <summary>
/// Gets a Standing Team's Households page. Who holds each Household, and which Households the Team's Rules cover, come
/// from the rules module through <see cref="ILoadStandingTeamProcessor"/>; nothing is worked out here. It writes nothing.
/// See <see cref="IGetStandingAssignmentsService"/>.
/// </summary>
/// <param name="teams">Checks the caller and loads the Team.</param>
public sealed class GetStandingAssignmentsService(ILoadStandingTeamProcessor teams) : IGetStandingAssignmentsService
{
    /// <inheritdoc />
    public async Task<StandingAssignments> GetAsync(int teamId, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        var holds = team.Holds;

        var entries = team.Rows
            .OrderBy(r => team.Households[r.HouseholdId].SortName, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.HouseholdId)
            .Select(r =>
            {
                var household = team.Households[r.HouseholdId];
                return new StandingHouseholdEntry(
                    household.HouseholdId, household.Name, household.FirstPersonId, household.FirstPersonName, household.Address,
                    r.CaregiverId, r.CaregiverId is { } holder ? team.NameOf(holder) : null, r.LastConnectionDate);
            })
            .ToList();

        return new StandingAssignments(
            team.TeamId, team.TeamName, team.CoordinatorId, team.CoordinatorId is { } coordinator ? team.NameOf(coordinator) : null,
            team.CaregiverIds.Select(id => new StandingCaregiver(id, team.NameOf(id), holds.Count(id))).ToList(),
            team.Waiting.Count,
            entries);
    }
}
