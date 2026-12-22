namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets the Persons who can be added to a Team as Caregivers. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetTeamCaregiverCandidatesService</c>.</remarks>
public interface IGetTeamCaregiverCandidatesService
{
    /// <summary>
    /// Gets the Persons a Caregiver may be chosen from: every Person whose Membership status counts as active, in order
    /// of last name then first name. The directory sets no age limit.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Persons. The form leaves out those already on the Team it is editing.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<IReadOnlyList<TeamPerson>> GetAsync(CancellationToken cancellationToken = default);
}
