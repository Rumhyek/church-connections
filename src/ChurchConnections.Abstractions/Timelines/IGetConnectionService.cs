namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// Gets one Connection in full for the Connection detail view, filtered for the caller: Mood, the Reason and the Note
/// follow per-field privacy for the Connection's Visitees, and whether the caller may change or remove it is answered by
/// the same rule that Change and Remove enforce.
/// </summary>
/// <remarks>Implemented in Domain by <c>GetConnectionService</c>. The Timelines page and the Person page both use it.</remarks>
public interface IGetConnectionService
{
    /// <summary>Gets a Connection.</summary>
    /// <param name="connectionId">The Connection.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Connection, or <see langword="null"/> when it does not exist, has been removed, or is in another church.</returns>
    /// <exception cref="Settings.NotPermittedException">There is no current Login.</exception>
    Task<ConnectionCard?> GetAsync(int connectionId, CancellationToken cancellationToken = default);
}
