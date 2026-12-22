using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Timelines;

/// <summary>
/// Builds the rows of the Timelines table for a set: every Connection with each Person in the span from any Team, their
/// Circumstances as bands, and their last completed Connection at any time. Whether Mood was recorded, and the name of a
/// Sensitive Circumstance, pass through <see cref="FieldAccess"/> for the row's own Person. See
/// <see cref="IGetTimelinesService"/>.
/// </summary>
/// <remarks>
/// The page orders the rows and drops the quiet ones with <c>TimelinePlanner</c>, over what this returns, so nothing is
/// ordered or filtered here beyond the stable name order.
/// </remarks>
/// <param name="authorize">Asks whether the caller may see Timelines.</param>
/// <param name="resolvers">Loads the resolver that says who is in the set.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTimelinesService(
    IAuthorizeActionProcessor authorize,
    ILoadTimelineSetResolverProcessor resolvers,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IGetTimelinesService
{
    private static readonly int[] Spans = [6, 12, 18, 24];

    /// <inheritdoc />
    public async Task<TimelineTable?> GetAsync(TimelineSet set, int spanMonths, CancellationToken cancellationToken = default)
    {
        if (!Spans.Contains(spanMonths))
        {
            throw new ArgumentOutOfRangeException(nameof(spanMonths), spanMonths, "The span is 6, 12, 18 or 24 months.");
        }

        await authorize.RequireAsync(Permission.SeeTimelines, cancellationToken);
        var resolver = await resolvers.LoadAsync(cancellationToken);
        if (resolver.Resolve(set) is not { } resolved)
        {
            return null;
        }

        var today = resolver.Today;
        var months = MonthColumns(today, spanMonths);
        var spanStart = months[0];
        var scope = resolver.Scope;
        var personIds = resolved.PersonIds.ToList();

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        // A retired Household, Kind or Team still reads as written, so these queries lift the deleted filter and test
        // the Person and the Connection themselves for removal.
        var persons = await context.Persons.AsNoTracking().IncludingDeleted()
            .Where(p => !p.IsDeleted && personIds.Contains(p.Id))
            .Select(p => new { p.Id, p.FirstName, p.LastName, HouseholdName = p.Household!.Name })
            .ToListAsync(cancellationToken);

        var inSpan = await context.Connections.AsNoTracking().IncludingDeleted()
            .Where(c => !c.IsDeleted && c.Date >= spanStart && c.Date <= today && c.Visitees.Any(v => personIds.Contains(v.PersonId)))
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

        // The last completed Connection is looked for over all time, not only the span, so a yearly visit stays accounted for.
        var completed = await context.Connections.AsNoTracking().IncludingDeleted()
            .Where(c => !c.IsDeleted && c.Outcome == Outcome.Completed && c.Date <= today)
            .SelectMany(c => c.Visitees.Where(v => personIds.Contains(v.PersonId)), (c, v) => new { v.PersonId, c.Date, c.Id, KindName = c.Kind!.Name })
            .ToListAsync(cancellationToken);
        var lastCompleted = completed
            .GroupBy(c => c.PersonId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.Date).ThenByDescending(c => c.Id).First());

        var circumstances = await context.Circumstances.AsNoTracking()
            .Where(c => personIds.Contains(c.PersonId) && c.StartDate <= today && (c.EndDate == null || c.EndDate >= spanStart))
            .OrderBy(c => c.StartDate).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        var types = await context.CircumstanceTypes.AsNoTracking().IncludingDeleted()
            .ToDictionaryAsync(t => t.Id, t => t, cancellationToken);

        var rows = new List<TimelinePerson>();
        foreach (var person in persons.OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id))
        {
            var access = scope.For(person.Id);

            var marks = inSpan
                .Where(c => c.VisiteeIds.Contains(person.Id))
                .Select(c => new TimelineMark(
                    c.Id, c.Date, c.Picture, c.Color, c.KindName, c.Outcome, c.CaregiverName,
                    scope.For(c.VisiteeIds).Mood(c.ArrivalFace, c.DepartureFace, c.MoodEnteredByCaregiver) is not null))
                .ToList();

            var bands = new List<TimelineBand>();
            foreach (var circumstance in circumstances.Where(c => c.PersonId == person.Id))
            {
                var type = types[circumstance.CircumstanceTypeId];
                if (access.Circumstance(type.Id, type.Name, type.IsSensitive) is not { } shown)
                {
                    continue;
                }

                // An ongoing Circumstance runs to today, the last column of the table.
                var end = circumstance.EndDate is { } ended && ended < today ? ended : today;
                bands.Add(new TimelineBand(shown.Label, circumstance.StartDate, end));
            }

            rows.Add(new TimelinePerson(
                person.Id, person.FirstName, person.LastName, person.HouseholdName, marks, bands,
                lastCompleted.TryGetValue(person.Id, out var last) ? new TimelineLastCompleted(last.Date, last.KindName) : null));
        }

        return new TimelineTable(resolved.Label, today, months, rows);
    }

    /// <summary>The first day of each month in the span, oldest first, ending with the month of <paramref name="today"/>.</summary>
    private static List<DateOnly> MonthColumns(DateOnly today, int spanMonths)
    {
        var current = new DateOnly(today.Year, today.Month, 1);
        return Enumerable.Range(0, spanMonths).Select(i => current.AddMonths(i - (spanMonths - 1))).ToList();
    }
}
