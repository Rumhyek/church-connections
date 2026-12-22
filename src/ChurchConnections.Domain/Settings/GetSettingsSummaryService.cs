using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets the line for every Settings section. See <see cref="IGetSettingsSummaryService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="summaries">One Processor per section that has a line. A section with none comes back with no text.</param>
public sealed class GetSettingsSummaryService(
    IAuthorizeActionProcessor authorize,
    IEnumerable<IGetSettingsSectionSummaryProcessor> summaries) : IGetSettingsSummaryService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<SettingsSectionSummary>> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        var result = new List<SettingsSectionSummary>();
        foreach (var section in Enum.GetValues<SettingsSection>())
        {
            var processor = summaries.FirstOrDefault(s => s.Section == section);
            result.Add(processor is null ? new SettingsSectionSummary(section, null, false) : await processor.GetAsync(cancellationToken));
        }

        return result;
    }
}
