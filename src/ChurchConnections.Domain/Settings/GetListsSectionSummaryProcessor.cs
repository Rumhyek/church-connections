using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Lists section: the count of each list ("4 Kinds, 8 Reasons, 6 Circumstances, 6 Membership statuses").</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetListsSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Lists;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var kinds = await context.Kinds.CountAsync(cancellationToken);
        var reasons = await context.Reasons.CountAsync(cancellationToken);
        var circumstances = await context.CircumstanceTypes.CountAsync(cancellationToken);
        var statuses = await context.MembershipStatuses.CountAsync(cancellationToken);
        var text = string.Join(", ",
            SectionSummaryWords.Count(kinds, "Kind", "Kinds"),
            SectionSummaryWords.Count(reasons, "Reason", "Reasons"),
            SectionSummaryWords.Count(circumstances, "Circumstance", "Circumstances"),
            SectionSummaryWords.Count(statuses, "Membership status", "Membership statuses"));
        return new SettingsSectionSummary(Section, text, false);
    }
}
