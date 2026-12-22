using System.Globalization;
using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// Gets a Committee Team's Care list. State, Lateness, order and Suggestions come from <see cref="TeamCare"/> and
/// <see cref="CareSuggestions"/> and are never worked out here; this Service adds the names, the Timeline and the words,
/// and passes every Reason and Circumstance through <see cref="FieldAccess"/> before it leaves Domain. See
/// <see cref="IGetCareListService"/>.
/// </summary>
/// <param name="contexts">Makes the context that reads names and Connections.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may see Care lists.</param>
/// <param name="fieldAccess">Makes the privacy scope for the read.</param>
/// <param name="time">The clock.</param>
public sealed class GetCareListService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
    TimeProvider time) : IGetCareListService
{
    /// <inheritdoc />
    public async Task<CommitteeCareList> GetAsync(int teamId, IReadOnlyCollection<string>? keepRowKeys = null, CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeCareLists, cancellationToken);
        var now = await access.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var snapshot = loaded.Snapshot;
        var today = CareListDay.Today(time);
        var team = snapshot.Teams.FirstOrDefault(t => t.Id == teamId);
        if (team is null || team.Type != TeamType.Committee)
        {
            throw new ArgumentException("The Team is not one of the church's Committee Teams.", nameof(teamId));
        }

        var list = TeamCare.Build(snapshot, loaded.FineTuning, today, teamId);
        var suggestions = CareSuggestions.ForTeam(snapshot, loaded.FineTuning, today, teamId).ToDictionary(s => s.RowKey);

        var rows = list.Rows.Where(r => r.Rank != CareRank.Current).ToList();
        var loggedBy = KeepRowsLoggedToday(snapshot, list, teamId, today, keepRowKeys ?? [], rows);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var months = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.TimelineMonths).SingleAsync(cancellationToken);
        var names = await LoadNamesAsync(context, snapshot, rows, cancellationToken);
        var detail = await DetailLoader.LoadAsync(context, snapshot, rows, today, months, scope, names, cancellationToken);

        var caregivers = team.CaregiverIds
            .Select(id => new CareListCaregiver(
                id, names.PersonName(id), names.Initials(id),
                list.Rows.Count(r => r.GoingSource == GoingSource.Assignment && r.GoingCaregiverId == id)))
            .ToList();

        var careRows = rows.Select(row => detail.Build(
            row,
            suggestions.TryGetValue(row.Key, out var suggested)
                ? new CareListSuggestion(suggested.CaregiverId, names.PersonName(suggested.CaregiverId), CareListWording.Reason(suggested.Reason))
                : null,
            loggedBy.GetValueOrDefault(row.Key),
            loggedBy.ContainsKey(row.Key))).ToList();

        var mayAct = now.IsAdmin || now.CoordinatedTeamIds.Contains(teamId);
        return new CommitteeCareList(
            teamId, await TeamNameAsync(context, teamId, cancellationToken), today.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
            list.NeedCount, list.OverdueCount, list.DueSoonCount,
            careRows, caregivers, months, today,
            mayAct, mayAct || (now.PersonId is not null && now.CaregiverTeamIds.Count > 0));
    }

    private static Task<string> TeamNameAsync(ChurchConnectionsContext context, int teamId, CancellationToken cancellationToken) =>
        context.Teams.Where(t => t.Id == teamId).Select(t => t.Name).SingleAsync(cancellationToken);

    /// <summary>
    /// Adds to <paramref name="rows"/> the kept rows that have just been satisfied by a completed Connection made today,
    /// and says who made it, so the page can keep its agenda still and say "Logged today".
    /// </summary>
    private static Dictionary<string, int> KeepRowsLoggedToday(
        CareSnapshot snapshot, TeamCareList list, int teamId, DateOnly today, IReadOnlyCollection<string> keep, List<CareRow> rows)
    {
        var loggedBy = new Dictionary<string, int>();
        var wanted = keep.ToHashSet();
        if (wanted.Count == 0)
        {
            return loggedBy;
        }

        foreach (var row in list.Rows.Where(r => r.Rank == CareRank.Current && wanted.Contains(r.Key) && r.State!.Last is { } last && last.Date == today))
        {
            rows.Add(row);
            loggedBy[row.Key] = row.State!.Last!.CaregiverId;
        }

        var open = CareNeeds.OpenNeeds(snapshot, today).Select(n => n.Id).ToHashSet();
        foreach (var need in snapshot.Needs.Where(n => n.TeamId == teamId && wanted.Contains($"need:{n.Id}") && !open.Contains(n.Id)))
        {
            var closing = snapshot.Connections.FirstOrDefault(c => c.NeedId == need.Id && c.Outcome == Outcome.Completed && c.Date == today);
            if (closing is null)
            {
                continue;
            }

            var row = new CareRow(teamId, CareRank.Need, null, need.Id, CareSubject.OfPerson(need.PersonId), null, need.RaisedOn, null, GoingSource.NoOne);
            rows.Add(row);
            loggedBy[row.Key] = closing.CaregiverId;
        }

        return loggedBy;
    }

    private static async Task<PersonNames> LoadNamesAsync(
        ChurchConnectionsContext context, CareSnapshot snapshot, IReadOnlyList<CareRow> rows, CancellationToken cancellationToken)
    {
        var persons = await context.Persons.AsNoTracking()
            .Select(p => new PersonName(p.Id, p.HouseholdId, p.FirstName, p.LastName))
            .ToListAsync(cancellationToken);
        var householdIds = rows.Where(r => r.Subject.Unit == Unit.Household).Select(r => r.Subject.Id).ToList();
        var households = await context.Households.AsNoTracking().Where(h => householdIds.Contains(h.Id)).ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        return new PersonNames(persons.ToDictionary(p => p.Id), households);
    }
}
