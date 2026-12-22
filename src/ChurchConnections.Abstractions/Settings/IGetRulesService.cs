namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets what the Rules section lists. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetRulesService</c>.</remarks>
public interface IGetRulesService
{
    /// <summary>Gets every Rule in use grouped by Team (Teams with none included), the Persons Uncovered by name, and the retired Rules.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The overview, worked out from today's Membership statuses and Circumstances.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RulesOverview> GetAsync(CancellationToken cancellationToken = default);
}
