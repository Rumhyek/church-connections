using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Gives the one-line summary of one Settings section. <see cref="GetSettingsSummaryService"/> asks every registered
/// one, so the ticket that builds a section adds its line by writing one of these and registering it in
/// <see cref="SettingsServiceCollectionExtensions.AddChurchConnectionsSettings"/>, and edits no shared code.
/// </summary>
public interface IGetSettingsSectionSummaryProcessor
{
    /// <summary>The section this Processor summarises.</summary>
    SettingsSection Section { get; }

    /// <summary>Gets the line, such as "12 months". The caller has already checked that the Login is an Admin.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The summary of <see cref="Section"/>.</returns>
    Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default);
}
