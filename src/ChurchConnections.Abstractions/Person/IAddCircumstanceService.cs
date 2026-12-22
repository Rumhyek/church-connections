namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Adds a Circumstance to a Person, starting today. A temporary type gets a review date of today plus the type's default
/// review period; an ongoing type gets none. The Coordinator of any Team, or an Admin, may: a Circumstance belongs to the
/// Person and not to a Team.
/// </summary>
/// <remarks>Implemented in Domain by <c>AddCircumstanceService</c>. The change is audited.</remarks>
public interface IAddCircumstanceService
{
    /// <summary>Adds the Circumstance.</summary>
    /// <param name="personId">The Person.</param>
    /// <param name="circumstanceTypeId">The Circumstance type.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended: <see cref="PersonEditOutcome.Done"/>, <see cref="PersonEditOutcome.NotFound"/> or <see cref="PersonEditOutcome.AlreadyHeld"/>.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller coordinates no Team and is not an Admin.</exception>
    Task<PersonEditOutcome> AddAsync(int personId, int circumstanceTypeId, CancellationToken cancellationToken = default);
}
