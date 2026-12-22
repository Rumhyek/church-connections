using ChurchConnections.Abstractions.Households;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Households;

/// <summary>
/// Proposes Standing assignments without saving anything. Every plan is worked out by <see cref="StandingPlans"/> in the
/// rules module; this Service loads the Team, checks who and what was asked, and adds the names. See
/// <see cref="IProposeStandingAssignmentsService"/>.
/// </summary>
/// <param name="teams">Checks the caller and loads the Team.</param>
public sealed class ProposeStandingAssignmentsService(ILoadStandingTeamProcessor teams) : IProposeStandingAssignmentsService
{
    private const string NoCaregiverName = "No Caregiver yet";

    /// <inheritdoc />
    public async Task<StandingSuggestion?> SuggestAsync(int teamId, int householdId, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        var row = team.Rows.FirstOrDefault(r => r.HouseholdId == householdId)
            ?? throw new ArgumentException("The Household is not one the Team's Rules cover.", nameof(householdId));

        var holds = team.Holds;
        if (StandingPlans.Suggest(holds, row.CaregiverId) is not { } suggested)
        {
            return null;
        }

        return new StandingSuggestion(suggested, team.NameOf(suggested), holds.Count(suggested) - (suggested == row.CaregiverId ? 1 : 0));
    }

    /// <inheritdoc />
    public async Task<StandingProposal> ProposeGivingOutAsync(int teamId, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        var waiting = team.Waiting.Select(r => team.Households[r.HouseholdId].ToPlan()).ToList();
        return Describe(team, StandingPlans.GiveAll(team.Holds, waiting));
    }

    /// <inheritdoc />
    public async Task<StandingProposal> ProposeSteppingDownAsync(int teamId, int departingCaregiverId, int? toCaregiverId, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        RequireOnTeam(team, departingCaregiverId, nameof(departingCaregiverId));
        if (toCaregiverId is { } to)
        {
            RequireOnTeam(team, to, nameof(toCaregiverId));
            if (to == departingCaregiverId)
            {
                throw new ArgumentException("The Caregiver stepping down cannot take their own Households.", nameof(toCaregiverId));
            }
        }

        return Describe(team, StandingPlans.StepDown(team.Holds, departingCaregiverId, toCaregiverId));
    }

    /// <inheritdoc />
    public async Task<StandingTakeProposal> ProposeTakingAsync(int teamId, int receiverId, int? count, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        RequireOnTeam(team, receiverId, nameof(receiverId));

        var take = StandingPlans.Take(team.Holds, receiverId, count is { } asked ? Math.Max(0, asked) : null);
        return new StandingTakeProposal(take.EvenShare, take.MostThatCanMove, Describe(team, take.Plan));
    }

    private static void RequireOnTeam(StandingTeam team, int caregiverId, string parameter)
    {
        if (!team.CaregiverIds.Contains(caregiverId))
        {
            throw new ArgumentException("The Caregiver is not on the Team.", parameter);
        }
    }

    private static StandingProposal Describe(StandingTeam team, StandingPlan plan) => new(
        plan.Moves.Select(m =>
        {
            var household = team.Households[m.HouseholdId];
            return new ProposedMove(
                household.HouseholdId, household.Name, household.FirstPersonName, household.Address,
                m.FromCaregiverId, m.FromCaregiverId is { } from ? team.NameOf(from) : null, m.ToCaregiverId, team.NameOf(m.ToCaregiverId));
        }).ToList(),
        plan.Loads.Select(l => new ProposedLoad(l.CaregiverId, l.CaregiverId is { } id ? team.NameOf(id) : NoCaregiverName, l.Before, l.After)).ToList());
}
