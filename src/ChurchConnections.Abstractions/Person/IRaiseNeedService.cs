namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Raises a Need for a Person: a one-off request for a Connection, belonging to one Team and carrying a Reason. The
/// Team's Coordinator or an Admin may; a Coordinator who names a Team they do not coordinate is refused.
/// </summary>
/// <remarks>Implemented in Domain by <c>RaiseNeedService</c>.</remarks>
public interface IRaiseNeedService
{
    /// <summary>Raises the Need, open from today.</summary>
    /// <param name="personId">The Person the Need is for.</param>
    /// <param name="text">What is wanted. Required.</param>
    /// <param name="teamId">The Team the Need belongs to. Required.</param>
    /// <param name="reasonId">The Reason. Required.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see cref="PersonEditOutcome.Done"/>, <see cref="PersonEditOutcome.NotFound"/> or <see cref="PersonEditOutcome.Incomplete"/>.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not the Team's Coordinator or an Admin.</exception>
    Task<PersonEditOutcome> RaiseAsync(int personId, string text, int teamId, int reasonId, CancellationToken cancellationToken = default);
}
