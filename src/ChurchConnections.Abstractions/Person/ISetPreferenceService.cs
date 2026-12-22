using ChurchConnections.Abstractions.People;

namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Sets a Person's Preference to a familiar Caregiver, different people or a named Caregiver, or clears it. The
/// Coordinator of any Team, or an Admin, may: a Preference belongs to the Person and not to a Team.
/// </summary>
/// <remarks>Implemented in Domain by <c>SetPreferenceService</c>. "No preference" is the absence of a Preference, not a fourth kind.</remarks>
public interface ISetPreferenceService
{
    /// <summary>Sets or clears the Preference.</summary>
    /// <param name="personId">The Person.</param>
    /// <param name="kind">The wish, or <see langword="null"/> for no Preference.</param>
    /// <param name="namedCaregiverId">The Caregiver, required for <see cref="PreferenceKind.NamedCaregiver"/> and ignored otherwise.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/>, <see cref="PersonEditOutcome.NotFound"/> or <see cref="PersonEditOutcome.NotACaregiver"/>.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller coordinates no Team and is not an Admin.</exception>
    Task<PersonEditOutcome> SetAsync(int personId, PreferenceKind? kind, int? namedCaregiverId, CancellationToken cancellationToken = default);
}
