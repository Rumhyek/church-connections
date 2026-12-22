using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Fine tuning section: "All at their defaults", or "2 changed from the default". Never a warning.</summary>
/// <param name="values">Reads the church's values.</param>
public sealed class GetFineTuningSectionSummaryProcessor(IGetFineTuningValuesProcessor values) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.FineTuning;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        var current = await values.GetAsync(cancellationToken);
        var changed = FineTuningDefinitions.All.Count(d => FineTuningDefinitions.IsChanged(d, current));
        return new SettingsSectionSummary(Section, changed == 0 ? "All at their defaults" : $"{changed} changed from the default", false);
    }
}
