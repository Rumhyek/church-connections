namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says which Persons are on a set of Teams, for the Team Coordinator column of field privacy. A Person is on a Team when
/// one of the Team's Rules covers them or their Household, or they have an open Need on the Team.
/// </summary>
/// <remarks>
/// Coverage and open Needs are the rules module's answers (<see cref="RulesModule.RuleCoverage"/> and
/// <see cref="RulesModule.CareNeeds"/>), so this Processor only gathers them and the privacy step itself stays pure.
/// Implemented by <see cref="GetPersonIdsOnTeamsProcessor"/>.
/// </remarks>
public interface IGetPersonIdsOnTeamsProcessor
{
    /// <summary>Gets the Persons on any of the Teams.</summary>
    /// <param name="teamIds">The Teams, normally those the current Login coordinates.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The Persons' identifiers.</returns>
    Task<IReadOnlySet<int>> GetAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default);
}
