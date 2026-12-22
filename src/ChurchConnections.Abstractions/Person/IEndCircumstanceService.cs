namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Ends a Person's Circumstance as of today: from today the Person no longer has it and the Rules that select on it stop
/// covering them. The row is kept with its end date, so a Timeline still draws it as a band. The Coordinator of any Team,
/// or an Admin, may.
/// </summary>
/// <remarks>Implemented in Domain by <c>EndCircumstanceService</c>. The change is audited.</remarks>
public interface IEndCircumstanceService
{
    /// <summary>Ends the Circumstance.</summary>
    /// <param name="circumstanceId">The Circumstance, as given in <see cref="PersonCircumstanceEntry.Id"/>.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/>, or <see cref="PersonEditOutcome.NotFound"/> when it does not exist or has already ended.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller coordinates no Team and is not an Admin.</exception>
    Task<PersonEditOutcome> EndAsync(int circumstanceId, CancellationToken cancellationToken = default);
}
