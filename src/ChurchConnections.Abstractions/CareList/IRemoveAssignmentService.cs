namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Clears a row's Assignment ("No one yet"), under the same check as <see cref="IMakeAssignmentService"/>. Implemented in
/// Domain by <c>RemoveAssignmentService</c>.
/// </summary>
public interface IRemoveAssignmentService
{
    /// <summary>Clears the Assignment. A row with none is left as it is.</summary>
    /// <param name="teamId">The Committee Team.</param>
    /// <param name="target">The due row.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes once it is saved.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not the Team's Coordinator or an Admin.</exception>
    /// <exception cref="ArgumentException">The Team is not a Committee Team.</exception>
    Task RemoveAsync(int teamId, CareRowTarget target, CancellationToken cancellationToken = default);
}
