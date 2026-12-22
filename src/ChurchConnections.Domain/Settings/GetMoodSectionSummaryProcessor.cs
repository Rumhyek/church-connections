using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Mood section: "Offered on Visit and Call", or, as a warning, "Offered on no Kind".</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetMoodSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Mood;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var offering = await context.Kinds.Where(k => k.OffersMood).OrderBy(k => k.SortOrder).ThenBy(k => k.Id).Select(k => k.Name).ToListAsync(cancellationToken);
        return offering.Count == 0
            ? new SettingsSectionSummary(Section, "Offered on no Kind", true)
            : new SettingsSectionSummary(Section, $"Offered on {SectionSummaryWords.JoinAnd(offering)}", false);
    }
}
