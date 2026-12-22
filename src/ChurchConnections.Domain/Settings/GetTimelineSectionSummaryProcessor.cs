using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Timeline length section: "12 months".</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTimelineSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.TimelineLength;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var months = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.TimelineMonths).SingleAsync(cancellationToken);
        return new SettingsSectionSummary(Section, $"{months} months", false);
    }
}
