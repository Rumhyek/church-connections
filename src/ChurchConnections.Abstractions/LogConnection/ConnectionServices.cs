using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>Gets what the Log form needs: its lists, its pre-fill and the caller's own due Persons, in one call.</summary>
/// <remarks>Implemented in Domain by <c>GetLogConnectionFormService</c>. The defaults are decided there, so a due row, a Person's page and a Need all give the same answer.</remarks>
public interface IGetLogConnectionFormService
{
    /// <summary>Builds the form for a starting point.</summary>
    /// <param name="start">Where the user came from. <see cref="LogStart.Empty"/> for nothing.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The form. Its pre-fill is <see langword="null"/> when no Visitee is known.</returns>
    /// <exception cref="NotPermittedException">The caller may not log, or may not correct the Connection asked for.</exception>
    /// <exception cref="InvalidConnectionException">The Person, Rule, Need or Connection does not exist.</exception>
    Task<LogConnectionForm> GetAsync(LogStart start, CancellationToken cancellationToken = default);
}

/// <summary>Searches Persons by name for the Visitee search.</summary>
/// <remarks>Implemented in Domain by <c>FindVisiteeService</c>.</remarks>
public interface IFindVisiteeService
{
    /// <summary>Finds Persons whose name contains every word of the text.</summary>
    /// <param name="text">What was typed.</param>
    /// <param name="maximum">The most to return. The prototype shows eight.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The Persons with their Household, by last name then first. Empty for empty text.</returns>
    /// <exception cref="NotPermittedException">The caller may not log.</exception>
    Task<IReadOnlyList<LogVisitee>> FindAsync(string text, int maximum = 8, CancellationToken cancellationToken = default);
}

/// <summary>Saves one Connection.</summary>
/// <remarks>Implemented in Domain by <c>LogConnectionService</c>. Saving writes no state: the next read computes it.</remarks>
public interface ILogConnectionService
{
    /// <summary>Records a Connection.</summary>
    /// <param name="request">What happened.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>The saved Connection, its Team and what it satisfied.</returns>
    /// <exception cref="NotPermittedException">The caller may not log for this Caregiver and Team.</exception>
    /// <exception cref="InvalidConnectionException">The request cannot be saved as asked.</exception>
    Task<SavedConnection> LogAsync(LogConnectionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Replaces the answers of a saved Connection.</summary>
/// <remarks>Implemented in Domain by <c>ChangeConnectionService</c>. Allowed to its Caregiver, to the Coordinator of the Team it was made for, and to an Admin.</remarks>
public interface IChangeConnectionService
{
    /// <summary>Changes a Connection.</summary>
    /// <param name="request">The Connection and its new answers.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>The Connection as saved, with the Need it closed or reopened, if the change did either.</returns>
    /// <exception cref="NotPermittedException">The caller may not change this Connection.</exception>
    /// <exception cref="InvalidConnectionException">The Connection does not exist or the request cannot be saved as asked.</exception>
    Task<SavedConnection> ChangeAsync(ChangeConnectionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Removes a Connection that should not exist, keeping its row hidden so it can be undone.</summary>
/// <remarks>Implemented in Domain by <c>RemoveConnectionService</c>. Allowed to the same callers as <see cref="IChangeConnectionService"/>.</remarks>
public interface IRemoveConnectionService
{
    /// <summary>Sets the Connection aside. It leaves every Timeline and counts toward no Rule.</summary>
    /// <param name="connectionId">The Connection.</param>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns>The Need that is open again, if the Connection had closed one.</returns>
    /// <exception cref="NotPermittedException">The caller may not remove this Connection.</exception>
    /// <exception cref="InvalidConnectionException">The Connection does not exist.</exception>
    Task<RemovedConnection> RemoveAsync(int connectionId, CancellationToken cancellationToken = default);
}
