using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>
/// Builds one Person's Timeline: every Connection with them from any Team, and their Circumstances as bands, over the
/// church's Timeline length. Whether Mood was recorded, and the name of a Sensitive Circumstance, pass through
/// <see cref="FieldAccess"/>. See <see cref="IGetPersonTimelineService"/>.
/// </summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="currentAccess">Says there is a current Login.</param>
/// <param name="fieldAccess">Makes the privacy step.</param>
/// <param name="time">The clock, for the day to treat as today.</param>
public sealed class GetPersonTimelineService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor currentAccess,
    IGetFieldAccessProcessor fieldAccess,
    TimeProvider time) : IGetPersonTimelineService
{
    /// <inheritdoc />
    public async Task<PersonTimeline?> GetAsync(int personId, CancellationToken cancellationToken = default)
    {
        await currentAccess.RequireAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        if (!await context.Persons.AnyAsync(p => p.Id == personId, cancellationToken))
        {
            return null;
        }

        var today = PersonPageClock.Today(time);
        var months = await context.Churches.AsNoTracking()
            .Where(c => c.Id == context.CurrentChurchId).Select(c => c.TimelineMonths).SingleAsync(cancellationToken);
        var from = today.AddMonths(-months);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);

        // Retired Kinds, Persons and Teams still read as written, so the whole query lifts the deleted filter and the
        // Connection itself is tested for removal here.
        var connections = await context.Connections.AsNoTracking().IncludingDeleted()
            .Where(c => !c.IsDeleted && c.Date >= from && c.Date <= today && c.Visitees.Any(v => v.PersonId == personId))
            .OrderBy(c => c.Date).ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id,
                c.Date,
                c.Outcome,
                c.ArrivalFace,
                c.DepartureFace,
                c.MoodEnteredByCaregiver,
                KindName = c.Kind!.Name,
                c.Kind.Picture,
                c.Kind.Color,
                CaregiverName = c.Caregiver!.FirstName + " " + c.Caregiver.LastName,
                VisiteeIds = c.Visitees.Select(v => v.PersonId).ToList(),
            })
            .ToListAsync(cancellationToken);

        var marks = connections
            .Select(c => new TimelineMark(
                c.Id, c.Date, c.Picture, c.Color, c.KindName, c.Outcome, c.CaregiverName,
                scope.For(c.VisiteeIds).Mood(c.ArrivalFace, c.DepartureFace, c.MoodEnteredByCaregiver) is not null))
            .ToList();

        var access = scope.For(personId);
        var circumstances = await context.Circumstances.AsNoTracking()
            .Where(c => c.PersonId == personId && c.StartDate <= today && (c.EndDate == null || c.EndDate >= from))
            .OrderBy(c => c.StartDate).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted()
            .ToDictionaryAsync(t => t.Id, t => t, cancellationToken);

        var bands = new List<TimelineBand>();
        foreach (var circumstance in circumstances)
        {
            var type = types[circumstance.CircumstanceTypeId];
            if (access.Circumstance(type.Id, type.Name, type.IsSensitive) is not { } shown)
            {
                continue;
            }

            // The band runs to the end date, or for a temporary Circumstance whose review date is still ahead to that
            // date, and otherwise to today, as the chart's TimelineBand asks.
            var end = circumstance.EndDate
                ?? (circumstance.ReviewDate is { } review && review > today ? review : today);
            bands.Add(new TimelineBand(shown.Label, circumstance.StartDate, end));
        }

        return new PersonTimeline(from, today, months, marks, bands);
    }
}
