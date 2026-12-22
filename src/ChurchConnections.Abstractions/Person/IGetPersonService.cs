namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Gets everything the Person page shows, filtered for the caller in one call. Every Role may open a Person; what each
/// may see of them is decided inside Domain (ADR 0006, ADR 0010), so a Sensitive Circumstance or Reason is already its
/// neutral label and a Custom field the caller may not see is not in the answer.
/// </summary>
/// <remarks>Implemented in Domain by <c>GetPersonService</c>. The Timeline is read through <see cref="IGetPersonTimelineService"/>.</remarks>
public interface IGetPersonService
{
    /// <summary>Gets a Person's page.</summary>
    /// <param name="personId">The Person.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The page's facts, or <see langword="null"/> when there is no such Person in the caller's church.</returns>
    /// <exception cref="Settings.NotPermittedException">There is no current Login.</exception>
    Task<PersonDetail?> GetAsync(int personId, CancellationToken cancellationToken = default);
}
