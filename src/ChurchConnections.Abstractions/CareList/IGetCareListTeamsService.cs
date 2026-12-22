namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Gets the Team chooser for Plan, Care list. Requires the See Care lists permission. Implemented in Domain by
/// <c>GetCareListTeamsService</c>, which takes its counts from the rules module so the chooser, Home and the Care list agree.
/// </summary>
public interface IGetCareListTeamsService
{
    /// <summary>Gets every Team of the current church, in the two lists the chooser shows.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The chooser.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller may not see Care lists.</exception>
    Task<CareListTeamChooser> GetAsync(CancellationToken cancellationToken = default);
}
