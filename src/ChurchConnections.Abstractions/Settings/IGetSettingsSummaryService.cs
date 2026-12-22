namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets the one-line summary of every Settings section, for the section list. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetSettingsSummaryService</c>, which collects the lines from one Processor per section.</remarks>
public interface IGetSettingsSummaryService
{
    /// <summary>Gets the summary of every section.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Nine summaries in the order of <see cref="SettingsSection"/>. A section whose line has not been supplied has no text.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<IReadOnlyList<SettingsSectionSummary>> GetAsync(CancellationToken cancellationToken = default);
}
