namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// Gets the rows of the Timelines table: one row per Person in a set, with every Connection with them in the span from
/// any Team, their Circumstances as bands, and their last completed Connection at any time. Mood and Sensitive
/// Circumstances follow the same per-field privacy as the rest of the application, decided for each row's Person.
/// </summary>
/// <remarks>
/// Implemented in Domain by <c>GetTimelinesService</c>. The page orders the rows and applies the quiet chip itself, over
/// what this returns, with <c>TimelinePlanner</c>.
/// </remarks>
public interface IGetTimelinesService
{
    /// <summary>Gets the table for a set.</summary>
    /// <param name="set">The set, from <see cref="IGetTimelineSetsService"/>.</param>
    /// <param name="spanMonths">How many months to show: 6, 12, 18 or 24.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The table, or <see langword="null"/> when the set's Team, Caregiver, Household or Circumstance type does not exist in the caller's church or may not be named by the caller.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="spanMonths"/> is not 6, 12, 18 or 24.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller's Role does not hold See Timelines.</exception>
    Task<TimelineTable?> GetAsync(TimelineSet set, int spanMonths, CancellationToken cancellationToken = default);
}
