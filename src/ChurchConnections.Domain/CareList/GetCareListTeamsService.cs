using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// Gets the Team chooser. The counts come from <see cref="TeamCare"/>, the same function Home and the Care list use, so
/// the three always agree. See <see cref="IGetCareListTeamsService"/>.
/// </summary>
/// <param name="contexts">Makes the context that reads the Teams and their people.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling and which Teams they are on.</param>
/// <param name="authorize">Asks whether the caller may see Care lists.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class GetCareListTeamsService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    TimeProvider time) : IGetCareListTeamsService
{
    /// <inheritdoc />
    public async Task<CareListTeamChooser> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeCareLists, cancellationToken);
        var now = await access.RequireAsync(cancellationToken);

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var today = CareListDay.Today(time);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teams = await context.Teams.AsNoTracking()
            .Select(t => new { t.Id, t.Name, t.Type, t.CoordinatorId, t.SortOrder, CaregiverCount = t.Caregivers.Count(c => !c.IsDeleted) })
            .ToListAsync(cancellationToken);
        var coordinatorIds = teams.Where(t => t.CoordinatorId is not null).Select(t => t.CoordinatorId!.Value).ToList();
        var coordinatorNames = await context.Persons.AsNoTracking()
            .Where(p => coordinatorIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => $"{p.FirstName} {p.LastName}", cancellationToken);

        var cards = teams.Select(t =>
        {
            var care = TeamCare.Build(loaded.Snapshot, loaded.FineTuning, today, t.Id);
            var coordinates = now.CoordinatedTeamIds.Contains(t.Id);
            var card = new CareListTeamCard(
                t.Id, t.Name, t.Type,
                t.CoordinatorId is { } c && coordinatorNames.TryGetValue(c, out var name) ? name : null,
                t.CaregiverCount, coordinates, coordinates || now.CaregiverTeamIds.Contains(t.Id),
                care.NeedCount, care.OverdueCount, care.DueSoonCount, care.CurrentCount, care.NoOneGoingCount);
            return (Card: card, t.SortOrder);
        }).ToList();

        // Most attention first: Needs plus Overdue, then rows with no one going, then Due soon, then the Team's place in Settings.
        IReadOnlyList<CareListTeamCard> Ordered(IEnumerable<(CareListTeamCard Card, int SortOrder)> list) => list
            .OrderByDescending(x => x.Card.NeedCount + x.Card.OverdueCount)
            .ThenByDescending(x => x.Card.NoOneGoingCount)
            .ThenByDescending(x => x.Card.DueSoonCount)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.Card.Name, StringComparer.Ordinal)
            .Select(x => x.Card)
            .ToList();

        return new CareListTeamChooser(
            Ordered(cards.Where(x => x.Card.IsYours)),
            Ordered(cards.Where(x => !x.Card.IsYours)));
    }
}
