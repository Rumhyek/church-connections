namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets what the Teams section lists. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetTeamsService</c>.</remarks>
public interface IGetTeamsService
{
    /// <summary>Gets every Team of the church with its Team type, Coordinator, Caregivers and counts.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Teams in the order the church keeps them.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<IReadOnlyList<TeamDetails>> GetAsync(CancellationToken cancellationToken = default);
}
