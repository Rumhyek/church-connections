namespace ChurchConnections.Abstractions.Settings;

/// <summary>How removing a Login ended.</summary>
public enum RemoveLoginOutcome
{
    /// <summary>The Login was removed and its sessions end at their next validation.</summary>
    Removed = 1,

    /// <summary>The Login is the last Admin, so it stays.</summary>
    LastAdmin = 2,

    /// <summary>There is no such Login in this church.</summary>
    NotFound = 3,
}

/// <summary>Removes a Login. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>RemoveLoginService</c>. The Person, their Connections and their place on a Team are untouched.</remarks>
public interface IRemoveLoginService
{
    /// <summary>Sets the Login aside and ends its sessions. Refuses to remove the last Admin.</summary>
    /// <param name="loginId">The Login to remove.</param>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<RemoveLoginOutcome> RemoveAsync(int loginId, CancellationToken cancellationToken = default);
}
