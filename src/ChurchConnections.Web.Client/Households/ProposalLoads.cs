using ChurchConnections.Abstractions.Households;

namespace ChurchConnections.Web.Client.Households;

/// <summary>
/// The arithmetic of a Coordinator unticking a Household in a proposal: each Caregiver's count once only the moves still
/// ticked are made. Who moves and where is the rules module's (through <see cref="IProposeStandingAssignmentsService"/>);
/// this only counts the moves left.
/// </summary>
public static class ProposalLoads
{
    /// <summary>
    /// Works out each Caregiver's count before and after a set of moves. Used where the Coordinator has unticked some of
    /// a proposal's Households, so the check step counts only those still ticked.
    /// </summary>
    /// <param name="caregivers">The Caregivers with their counts now, in Team order.</param>
    /// <param name="moves">The moves that would be made.</param>
    /// <returns>A row for each Caregiver in Team order.</returns>
    public static IReadOnlyList<ProposedLoad> After(IReadOnlyList<StandingCaregiver> caregivers, IReadOnlyCollection<ProposedMove> moves) =>
        caregivers.Select(c => new ProposedLoad(
            c.CaregiverId, c.Name, c.HouseholdCount,
            c.HouseholdCount - moves.Count(m => m.FromCaregiverId == c.CaregiverId) + moves.Count(m => m.ToCaregiverId == c.CaregiverId))).ToList();
}
