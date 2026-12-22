namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Moves a temporary Circumstance's review date forward by its type's default review period, counted from the current
/// review date, or from today if that date has passed. The Coordinator of any Team, or an Admin, may.
/// </summary>
/// <remarks>Implemented in Domain by <c>ExtendCircumstanceService</c>. The sum is <c>CircumstanceReviews.ExtendedReviewDate</c> in the rules module. The change is audited.</remarks>
public interface IExtendCircumstanceService
{
    /// <summary>Extends the Circumstance.</summary>
    /// <param name="circumstanceId">The Circumstance, as given in <see cref="PersonCircumstanceEntry.Id"/>.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/>, <see cref="PersonEditOutcome.NotFound"/> or <see cref="PersonEditOutcome.NotTemporary"/>.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller coordinates no Team and is not an Admin.</exception>
    Task<PersonEditOutcome> ExtendAsync(int circumstanceId, CancellationToken cancellationToken = default);
}
