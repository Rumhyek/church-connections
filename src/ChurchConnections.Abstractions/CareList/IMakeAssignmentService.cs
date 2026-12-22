namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Records that a Caregiver will make a due Connection, replacing any Assignment for that row. Accepting a Suggestion and
/// choosing another Caregiver are the same call. Refused unless the caller is the Team's Coordinator or an Admin.
/// Implemented in Domain by <c>MakeAssignmentService</c>. An Assignment has no period: it stands until its Connection
/// is completed or someone changes or clears it.
/// </summary>
public interface IMakeAssignmentService
{
    /// <summary>Makes the Assignment.</summary>
    /// <param name="teamId">The Committee Team whose Care list it is made on.</param>
    /// <param name="target">The due row.</param>
    /// <param name="caregiverId">The Caregiver who will go. They must be on the Team.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes once it is saved.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not the Team's Coordinator or an Admin.</exception>
    /// <exception cref="ArgumentException">The Team is not a Committee Team, the row is not one of its due rows, or the Caregiver is not on it.</exception>
    Task MakeAsync(int teamId, CareRowTarget target, int caregiverId, CancellationToken cancellationToken = default);
}
