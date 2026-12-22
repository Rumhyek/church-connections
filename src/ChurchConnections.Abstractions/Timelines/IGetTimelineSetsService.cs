namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// Gets the sets of Persons the caller can look at on the Timelines page, each with its count, together with the Kinds
/// for the page's key and the set and span the page opens on.
/// </summary>
/// <remarks>
/// Implemented in Domain by <c>GetTimelineSetsService</c>. The count of each set is the number of rows
/// <see cref="IGetTimelinesService"/> returns for it, because both resolve the set the same way.
/// </remarks>
public interface IGetTimelineSetsService
{
    /// <summary>Gets the sets.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The sets and the key.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller's Role does not hold See Timelines.</exception>
    Task<TimelineSetList> GetAsync(CancellationToken cancellationToken = default);
}
