using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says what changing a Team's type would touch. See <see cref="IPreviewTeamTypeChangeService"/>. Standing assignments are
/// never deleted by a change of type, so the count is of the rows that are in place now and would be set aside or come back.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class PreviewTeamTypeChangeService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IPreviewTeamTypeChangeService
{
    /// <inheritdoc />
    public async Task<TeamTypeChangePreview> PreviewAsync(int teamId, TeamType proposedType, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var current = await context.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(t => (TeamType?)t.Type).SingleOrDefaultAsync(cancellationToken);
        if (current is null || current == proposedType)
        {
            return new TeamTypeChangePreview(TeamTypeChangeEffect.None, 0, null);
        }

        var count = await context.StandingAssignments.CountAsync(a => a.TeamId == teamId, cancellationToken);
        if (proposedType == TeamType.Committee)
        {
            return count == 0
                ? new TeamTypeChangePreview(TeamTypeChangeEffect.None, 0, null)
                : new TeamTypeChangePreview(
                    TeamTypeChangeEffect.SetsAsideStanding, count,
                    $"Changing to Committee keeps its {Count(count)} but stops using them. Nothing is deleted, and they return if you change it back.");
        }

        return count == 0
            ? new TeamTypeChangePreview(TeamTypeChangeEffect.StartsWithNoCaregiver, 0, "Changing to Standing starts every Household with no Caregiver yet. Set them on the Team's Households page.")
            : new TeamTypeChangePreview(TeamTypeChangeEffect.RestoresStanding, count, $"Changing to Standing brings back its {Count(count)}.");
    }

    private static string Count(int n) => n == 1 ? "1 Standing assignment" : $"{n} Standing assignments";
}
