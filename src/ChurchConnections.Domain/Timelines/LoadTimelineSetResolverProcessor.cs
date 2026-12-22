using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Timelines;

/// <summary>Loads a <see cref="TimelineSetResolver"/>. See <see cref="ILoadTimelineSetResolverProcessor"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="snapshots">Loads the rules module's snapshot.</param>
/// <param name="currentAccess">Reads who is calling.</param>
/// <param name="fieldAccess">Makes the privacy scope.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class LoadTimelineSetResolverProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor currentAccess,
    IGetFieldAccessProcessor fieldAccess,
    TimeProvider time) : ILoadTimelineSetResolverProcessor
{
    /// <inheritdoc />
    public async Task<TimelineSetResolver> LoadAsync(CancellationToken cancellationToken = default)
    {
        var caller = await currentAccess.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        var care = await snapshots.LoadAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teams = await context.Teams.AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new TimelineSetName(t.Id, t.Name)).ToListAsync(cancellationToken);
        var households = await context.Households.AsNoTracking()
            .Where(h => h.Persons.Any())
            .OrderBy(h => h.Name).ThenBy(h => h.Id)
            .Select(h => new TimelineSetName(h.Id, h.Name)).ToListAsync(cancellationToken);
        var people = await context.Persons.AsNoTracking()
            .Select(p => new { p.Id, p.FirstName, p.LastName }).ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new TimelineCircumstanceTypeName(t.Id, t.Name, t.IsSensitive)).ToListAsync(cancellationToken);

        return new TimelineSetResolver(
            care.Snapshot,
            DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime),
            scope,
            caller.PersonId,
            teams,
            households,
            people.ToDictionary(p => p.Id, p => $"{p.FirstName} {p.LastName}"),
            types);
    }
}
