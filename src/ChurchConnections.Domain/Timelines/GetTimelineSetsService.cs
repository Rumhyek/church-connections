using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Timelines;

/// <summary>
/// Lists the sets the caller can look at, each with the number of Persons in it, resolved by the same
/// <see cref="TimelineSetResolver"/> that <see cref="GetTimelinesService"/> uses. See <see cref="IGetTimelineSetsService"/>.
/// </summary>
/// <param name="authorize">Asks whether the caller may see Timelines.</param>
/// <param name="currentAccess">Reads the caller's Teams.</param>
/// <param name="resolvers">Loads the resolver.</param>
/// <param name="timelineLength">Reads the Timeline length from Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTimelineSetsService(
    IAuthorizeActionProcessor authorize,
    IGetCurrentAccessProcessor currentAccess,
    ILoadTimelineSetResolverProcessor resolvers,
    IGetTimelineLengthService timelineLength,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IGetTimelineSetsService
{
    /// <inheritdoc />
    public async Task<TimelineSetList> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeTimelines, cancellationToken);
        var caller = await currentAccess.RequireAsync(cancellationToken);
        var resolver = await resolvers.LoadAsync(cancellationToken);

        TimelineSetChoice Choice(TimelineSet set, string? label = null)
        {
            var resolved = resolver.Resolve(set)!;
            return new TimelineSetChoice(set, label ?? resolved.Label, resolved.PersonIds.Count);
        }

        var teams = resolver.Teams.Select(t => Choice(TimelineSet.OfTeam(t.Id), t.Name)).ToList();
        var myHouseholds = resolver.MyHouseholds is { } mine ? Choice(mine) : null;
        var caregivers = resolver.OtherCaregiversHoldingStanding()
            .Select(c => Choice(TimelineSet.OfCaregiverStanding(c.Id), c.Name)).ToList();
        var households = resolver.Households.Select(h => Choice(TimelineSet.OfHousehold(h.Id), $"The {h.Name} household")).ToList();
        var circumstanceTypes = resolver.CircumstanceTypes
            .Select(t => TimelineSet.OfCircumstanceType(t.Id))
            .Where(set => resolver.Resolve(set) is not null)
            .Select(set => Choice(set))
            .ToList();

        var ownTeamIds = caller.CaregiverTeamIds.Union(caller.CoordinatedTeamIds).ToHashSet();
        var startingTeam = resolver.Teams.FirstOrDefault(t => ownTeamIds.Contains(t.Id));
        var startingSet = startingTeam is null ? TimelineSet.Everyone : TimelineSet.OfTeam(startingTeam.Id);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking()
            .OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new TimelineKindKey(k.Name, k.Picture, k.Color)).ToListAsync(cancellationToken);
        var months = await timelineLength.GetAsync(cancellationToken);

        return new TimelineSetList(
            teams, myHouseholds, Choice(TimelineSet.Everyone, "Everyone"), caregivers, households, circumstanceTypes,
            kinds, startingSet, months, resolver.MoodMayBeSeen);
    }
}
