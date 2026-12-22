namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says which Persons are on a set of Teams, for the Team Coordinator column of field privacy. A Person is on a Team when
/// one of the Team's Rules covers them or their Household, or they have an open Need on the Team.
/// </summary>
/// <remarks>
/// This is the one place field privacy depends on coverage and open Needs. The rules module owns those answers; this
/// Processor reads the same tables for now, so the privacy step stays pure, and is the one place to point at the rules
/// module's own coverage and open-Need functions. Implemented by <see cref="GetPersonIdsOnTeamsProcessor"/>.
/// </remarks>
public interface IGetPersonIdsOnTeamsProcessor
{
    /// <summary>Gets the Persons on any of the Teams.</summary>
    /// <param name="teamIds">The Teams, normally those the current Login coordinates.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The Persons' identifiers.</returns>
    Task<IReadOnlySet<int>> GetAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default);
}
