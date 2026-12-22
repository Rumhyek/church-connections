namespace ChurchConnections.Domain.Timelines;

/// <summary>
/// Loads what <see cref="TimelineSetResolver"/> needs for the current Login and day: the rules module's snapshot, the
/// names, and the caller's field privacy.
/// </summary>
/// <remarks>Implemented by <see cref="LoadTimelineSetResolverProcessor"/>. Used by <c>GetTimelinesService</c> and <c>GetTimelineSetsService</c>, so both resolve a set the same way.</remarks>
public interface ILoadTimelineSetResolverProcessor
{
    /// <summary>Loads the resolver.</summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>The resolver.</returns>
    /// <exception cref="Abstractions.Settings.NotPermittedException">There is no current Login.</exception>
    Task<TimelineSetResolver> LoadAsync(CancellationToken cancellationToken = default);
}
