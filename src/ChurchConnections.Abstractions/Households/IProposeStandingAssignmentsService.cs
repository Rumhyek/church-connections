namespace ChurchConnections.Abstractions.Households;

/// <summary>The Caregiver suggested for one Household, and why: they hold the fewest.</summary>
/// <param name="CaregiverId">The suggested Caregiver.</param>
/// <param name="CaregiverName">Their full name.</param>
/// <param name="HouseholdCount">How many Households they hold, the Household itself not counted if they already hold it.</param>
public sealed record StandingSuggestion(int CaregiverId, string CaregiverName, int HouseholdCount);

/// <summary>One Household a proposal would move.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="Name">The Household's name.</param>
/// <param name="FirstPersonName">The first Person's full name.</param>
/// <param name="Address">The Household's address, or <see langword="null"/>.</param>
/// <param name="FromCaregiverId">Who holds it now, or <see langword="null"/> when it has no Caregiver yet.</param>
/// <param name="FromCaregiverName">That Caregiver's full name, or <see langword="null"/>.</param>
/// <param name="ToCaregiverId">Who would hold it.</param>
/// <param name="ToCaregiverName">Their full name.</param>
public sealed record ProposedMove(
    int HouseholdId,
    string Name,
    string FirstPersonName,
    string? Address,
    int? FromCaregiverId,
    string? FromCaregiverName,
    int ToCaregiverId,
    string ToCaregiverName);

/// <summary>How many Households a Caregiver holds now and would hold after a proposal.</summary>
/// <param name="CaregiverId">The Caregiver, or <see langword="null"/> for the Households that have no Caregiver yet.</param>
/// <param name="Name">The Caregiver's full name, or "No Caregiver yet".</param>
/// <param name="Before">The count now.</param>
/// <param name="After">The count if the proposal were applied.</param>
public sealed record ProposedLoad(int? CaregiverId, string Name, int Before, int After);

/// <summary>
/// A proposal that has saved nothing. To apply it, send each move as a <see cref="StandingChange"/> to
/// <see cref="IChangeStandingAssignmentsService"/>, with the move's from-Caregiver as the one expected now.
/// </summary>
/// <param name="Moves">The Households that would move.</param>
/// <param name="Loads">A row for each Caregiver in Team order, plus "No Caregiver yet" when the proposal changes that count.</param>
public sealed record StandingProposal(IReadOnlyList<ProposedMove> Moves, IReadOnlyList<ProposedLoad> Loads);

/// <summary>A proposal to move a number of Households to one receiver, with the figures shown beside the number.</summary>
/// <param name="EvenShare">How many the receiver would take to hold about the average of everyone.</param>
/// <param name="MostThatCanMove">The most that can move: everything the other Caregivers hold.</param>
/// <param name="Proposal">The Households that would move.</param>
public sealed record StandingTakeProposal(int EvenShare, int MostThatCanMove, StandingProposal Proposal);

/// <summary>
/// Proposes Standing assignments without saving anything: the app suggests and the Coordinator decides. Every proposal
/// is worked out by the rules module, and every one counts Households as they stand once its earlier steps are made. Only
/// the Team's Coordinator and Admins may ask. Implemented in Domain by <c>ProposeStandingAssignmentsService</c>.
/// </summary>
public interface IProposeStandingAssignmentsService
{
    /// <summary>Suggests who should hold one Household: the Caregiver holding the fewest, the Team's order breaking a tie.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="householdId">The Household.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The suggestion, or <see langword="null"/> for a Team with no Caregivers.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    Task<StandingSuggestion?> SuggestAsync(int teamId, int householdId, CancellationToken cancellationToken = default);

    /// <summary>Proposes every Household with no Caregiver yet: in name order, each to whoever holds the fewest at that moment.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The proposal. It has no moves when no Household waits.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    Task<StandingProposal> ProposeGivingOutAsync(int teamId, CancellationToken cancellationToken = default);

    /// <summary>Proposes where a departing Caregiver's Households go: all to one Caregiver, or spread among the others.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="departingCaregiverId">The Caregiver stepping down.</param>
    /// <param name="toCaregiverId">The Caregiver who takes them all, or <see langword="null"/> to spread them, each to whoever of the others then holds the fewest.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The proposal.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    /// <exception cref="ArgumentException">A Caregiver is not on the Team, or the Caregiver taking them all is the one stepping down.</exception>
    Task<StandingProposal> ProposeSteppingDownAsync(int teamId, int departingCaregiverId, int? toCaregiverId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Proposes moving a number of Households to one Caregiver, taking from the largest loads first, grouped in the
    /// proposal by the Caregiver they come from.
    /// </summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="receiverId">The Caregiver who receives. They may hold none yet.</param>
    /// <param name="count">How many to move, or <see langword="null"/> for the even share. More than can move is cut to what can.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The proposal with the even share and the most that can move.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    /// <exception cref="ArgumentException">The Caregiver is not on the Team.</exception>
    Task<StandingTakeProposal> ProposeTakingAsync(int teamId, int receiverId, int? count, CancellationToken cancellationToken = default);
}
