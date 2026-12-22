namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Gets the marks and bands for one Person's Timeline, from every Team, over the church's Timeline length. Mood and
/// Sensitive Circumstances follow the same per-field privacy as the rest of the page.
/// </summary>
/// <remarks>Implemented in Domain by <c>GetPersonTimelineService</c>. The foundation issues supplied the chart but no Service for one Person's rows, so this page adds it.</remarks>
public interface IGetPersonTimelineService
{
    /// <summary>Gets a Person's Timeline.</summary>
    /// <param name="personId">The Person.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Timeline, or <see langword="null"/> when there is no such Person in the caller's church.</returns>
    /// <exception cref="Settings.NotPermittedException">There is no current Login.</exception>
    Task<PersonTimeline?> GetAsync(int personId, CancellationToken cancellationToken = default);
}
