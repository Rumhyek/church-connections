namespace ChurchConnections.Abstractions.Households;

/// <summary>
/// Counts the Standing assignments a Team holds whether or not they are in use, so the Team type form can say exactly how
/// many are kept when an Admin changes a Standing Team to Committee, and how many return when it is changed back. Admin
/// only, like Settings. It counts every Standing assignment not replaced or removed, a single Person's included, which is
/// the figure <c>IGetTeamsService</c> reports as <c>StandingAssignmentCount</c>. Implemented in Domain by
/// <c>GetKeptStandingAssignmentCountService</c>.
/// </summary>
public interface IGetKeptStandingAssignmentCountService
{
    /// <summary>Gets the count.</summary>
    /// <param name="teamId">The Team, of either type.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>How many Standing assignments the Team holds. Zero for a Team that never was Standing.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<int> GetAsync(int teamId, CancellationToken cancellationToken = default);
}
