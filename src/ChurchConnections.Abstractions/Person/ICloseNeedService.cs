namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Closes an open Need by hand. Only its Team's Coordinator or an Admin may. Otherwise a Need closes only when a completed
/// Connection is logged from it; nothing on this page reopens one closed by hand, and raising it again is a new Need.
/// </summary>
/// <remarks>Implemented in Domain by <c>CloseNeedService</c>.</remarks>
public interface ICloseNeedService
{
    /// <summary>Closes the Need as of today.</summary>
    /// <param name="needId">The Need, as given in <see cref="PersonNeedEntry.NeedId"/>.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/>, or <see cref="PersonEditOutcome.NotFound"/> when there is no such Need or it is not open.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not the Need's Team's Coordinator or an Admin.</exception>
    Task<PersonEditOutcome> CloseAsync(int needId, CancellationToken cancellationToken = default);
}
