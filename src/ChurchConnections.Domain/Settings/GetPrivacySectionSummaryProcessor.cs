using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Privacy section: "Notes off; 3 fields never print". The fields are the rows <see cref="GetPrivacySettingsService"/> returns.</summary>
/// <param name="privacy">Reads the Privacy table.</param>
public sealed class GetPrivacySectionSummaryProcessor(IGetPrivacySettingsService privacy) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Privacy;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await privacy.GetAsync(cancellationToken);
        var never = settings.Fields.Count(f => !f.MayPrint);
        var text = $"Notes {(settings.NotesEnabled ? "on" : "off")}; {SectionSummaryWords.Count(never, "field", "fields")} never {(never == 1 ? "prints" : "print")}";
        return new SettingsSectionSummary(Section, text, false);
    }
}
