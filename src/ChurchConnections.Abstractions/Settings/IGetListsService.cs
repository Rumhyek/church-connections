namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets the four lists the Lists section shows, with what uses each word. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetListsService</c>.</remarks>
public interface IGetListsService
{
    /// <summary>Gets the Kinds, Reasons, Membership statuses and Circumstance types.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The lists. A word is marked removable only when nothing uses it.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<ListsOverview> GetAsync(CancellationToken cancellationToken = default);
}
