using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets what the Teams section lists. See <see cref="IGetTeamsService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTeamsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetTeamsService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<TeamDetails>> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var teams = await context.Teams.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToListAsync(cancellationToken);
        var caregivers = await context.TeamCaregivers.AsNoTracking().Include(c => c.Person)
            .Where(c => !c.IsDeleted).OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync(cancellationToken);
        var rules = await context.Rules.AsNoTracking().GroupBy(r => r.TeamId).Select(g => new { TeamId = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        var standing = await context.StandingAssignments.AsNoTracking().GroupBy(a => a.TeamId).Select(g => new { TeamId = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);

        return teams.Select(team =>
        {
            var people = caregivers.Where(c => c.TeamId == team.Id && c.Person is not null).Select(c => TeamPersonNames.Of(c.Person!)).ToList();
            return new TeamDetails(
                team.Id, team.Name, team.Type,
                people.FirstOrDefault(p => p.PersonId == team.CoordinatorId),
                people,
                rules.FirstOrDefault(r => r.TeamId == team.Id)?.Count ?? 0,
                standing.FirstOrDefault(a => a.TeamId == team.Id)?.Count ?? 0);
        }).ToList();
    }
}
