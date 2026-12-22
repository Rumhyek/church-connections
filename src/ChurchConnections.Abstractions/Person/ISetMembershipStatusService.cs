namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Sets a Person's Membership status and records the day it was set, which the rules module needs to know when a Rule
/// began covering them. An Admin only: a Coordinator is refused.
/// </summary>
/// <remarks>Implemented in Domain by <c>SetMembershipStatusService</c>. Import also sets the status; that is not this Service.</remarks>
public interface ISetMembershipStatusService
{
    /// <summary>Sets the status. Choosing the status the Person already has changes nothing, so the day it was set is kept.</summary>
    /// <param name="personId">The Person.</param>
    /// <param name="membershipStatusId">A Membership status of the church's list.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/> or <see cref="PersonEditOutcome.NotFound"/>.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<PersonEditOutcome> SetAsync(int personId, int membershipStatusId, CancellationToken cancellationToken = default);
}
