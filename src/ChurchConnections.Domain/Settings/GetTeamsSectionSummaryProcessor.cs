using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>The line for the Teams section: how many Teams and how many distinct Caregivers ("3 Teams, 7 Caregivers").</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTeamsSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Teams;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teams = await context.Teams.CountAsync(cancellationToken);
        var caregivers = await context.TeamCaregivers.Where(c => !c.IsDeleted).Select(c => c.PersonId).Distinct().CountAsync(cancellationToken);
        return new SettingsSectionSummary(Section, $"{SectionSummaryWords.Count(teams, "Team", "Teams")}, {SectionSummaryWords.Count(caregivers, "Caregiver", "Caregivers")}", false);
    }
}
