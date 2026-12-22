using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Home;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Home;

/// <summary>
/// Gets Home. State, Lateness, who is going, Uncovered and "up for review" all come from the rules module
/// (<see cref="TeamCare"/>, <see cref="RuleCoverage"/>, <see cref="CircumstanceReviews"/>) and are never worked out
/// here; this Service decides which parts the user has, adds names and passes every Reason and Circumstance through
/// <see cref="FieldAccess"/>. Nothing is cached, so Home is never behind the Care list. See <see cref="IGetHomeService"/>.
/// </summary>
/// <param name="contexts">Makes the context that reads names, Imports and Teams.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling, which Teams they are on and whether they are an Admin.</param>
/// <param name="fieldAccess">Makes the privacy scope for the read.</param>
/// <param name="time">The clock.</param>
public sealed class GetHomeService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    IGetFieldAccessProcessor fieldAccess,
    TimeProvider time) : IGetHomeService
{
    /// <summary>How many rows one of the user's own groups shows before it links onward.</summary>
    public const int OwnGroupRows = 5;

    /// <summary>How many rows a "No one going" or "No Caregiver yet" group shows before "And N more".</summary>
    public const int WaitingGroupRows = 3;

    /// <inheritdoc />
    public async Task<HomeOverview> GetAsync(CancellationToken cancellationToken = default)
    {
        var now = await access.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);
        var loaded = await snapshots.LoadAsync(cancellationToken);
        var snapshot = loaded.Snapshot;
        var today = CareListDay.Today(time);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teamRows = await context.Teams.AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .Select(t => new HomeTeam(t.Id, t.Name, t.Type))
            .ToListAsync(cancellationToken);
        var teams = teamRows.ToDictionary(t => t.TeamId);
        var persons = await context.Persons.AsNoTracking()
            .Select(p => new PersonName(p.Id, p.HouseholdId, p.FirstName, p.LastName))
            .ToListAsync(cancellationToken);
        var households = await context.Households.AsNoTracking().ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        var names = new PersonNames(persons.ToDictionary(p => p.Id), households);

        // A Caregiver on no Team and a Coordinator of none have no list of their own. A Coordinator is always a Caregiver
        // of the Team, and the union is taken so that a Login never loses a Team it holds either way.
        var myTeams = teamRows.Where(t => now.CaregiverTeamIds.Contains(t.TeamId) || now.CoordinatedTeamIds.Contains(t.TeamId)).ToList();
        var coordinatedTeams = teamRows.Where(t => now.CoordinatedTeamIds.Contains(t.TeamId)).ToList();
        var decideTeams = now.IsAdmin ? teamRows : coordinatedTeams;

        var careByTeam = teamRows
            .Where(t => myTeams.Contains(t) || decideTeams.Contains(t))
            .ToDictionary(t => t.TeamId, t => TeamCare.Build(snapshot, loaded.FineTuning, today, t.TeamId));
        var needed = careByTeam.Values.SelectMany(c => c.Rows).ToList();
        var builder = await HomeRowBuilder.LoadAsync(context, needed, today, scope, names, teams, cancellationToken);

        var greeting = new HomeGreeting(
            now.PersonId is { } me && persons.Any(p => p.Id == me) ? names.FirstName(me) : null,
            today, myTeams, coordinatedTeams);

        HomeToSee? toSee = null;
        if (now.PersonId is { } caregiverId && myTeams.Count > 0)
        {
            toSee = BuildToSee(caregiverId, myTeams, careByTeam, builder);
        }

        HomeToDecide? toDecide = null;
        if (decideTeams.Count > 0 || now.IsAdmin)
        {
            toDecide = await BuildToDecideAsync(context, now, decideTeams, careByTeam, builder, loaded, names, scope, today, cancellationToken);
        }

        return new HomeOverview(greeting, toSee, toDecide);
    }

    private static HomeToSee BuildToSee(
        int caregiverId, IReadOnlyList<HomeTeam> myTeams, IReadOnlyDictionary<int, TeamCareList> careByTeam, HomeRowBuilder builder)
    {
        // A row waiting for a Connection is the user's when they are going: an Assignment, or a Standing assignment. A
        // completed Connection ends an Assignment, so a Current row on a Committee Team is the user's when they made the
        // Connection that made it Current; otherwise their own Overdue row would leave their count the moment they logged it.
        var mine = myTeams
            .SelectMany(t => careByTeam[t.TeamId].Rows.Where(r =>
                r.GoingCaregiverId == caregiverId
                || (r.Rank == CareRank.Current && t.Type == TeamType.Committee && r.State?.Last?.CaregiverId == caregiverId)))
            .ToList();

        // Worst first across Teams: Lateness already puts a short Interval a little late ahead of a long one the same days
        // late. The same keys as the Team's own order keep two reads identical.
        List<CareRow> Ordered(CareRank rank) => mine
            .Where(r => r.Rank == rank)
            .OrderBy(r => r.NeedRaisedOn)
            .ThenByDescending(r => r.State?.Lateness ?? 0)
            .ThenBy(r => r.State?.Due)
            .ThenBy(r => r.TeamId).ThenBy(r => r.RuleId ?? 0).ThenBy(r => r.Subject.Unit).ThenBy(r => r.Subject.Id).ThenBy(r => r.NeedId ?? 0)
            .ToList();

        var needs = Group(Ordered(CareRank.Need), myTeams, builder);
        var overdue = Group(Ordered(CareRank.Overdue), myTeams, builder);
        var dueSoon = Group(Ordered(CareRank.DueSoon), myTeams, builder);
        var leadsTo = myTeams.FirstOrDefault(t => t.Type == TeamType.Standing) ?? myTeams[0];

        return new HomeToSee(
            needs.Total, overdue.Total, dueSoon.Total, mine.Count(r => r.Rank == CareRank.Current),
            needs, overdue, dueSoon, myTeams, leadsTo.TeamId);
    }

    private static HomeOwnGroup Group(IReadOnlyList<CareRow> rows, IReadOnlyList<HomeTeam> myTeams, HomeRowBuilder builder)
    {
        var shown = rows.Take(OwnGroupRows).ToList();
        var more = myTeams
            .Select(t => new HomeMoreOnTeam(t, rows.Count(r => r.TeamId == t.TeamId) - shown.Count(r => r.TeamId == t.TeamId)))
            .Where(m => m.Hidden > 0)
            .ToList();
        return new HomeOwnGroup(rows.Count, shown.Select(builder.Build).ToList(), more);
    }

    private static async Task<HomeToDecide> BuildToDecideAsync(
        ChurchConnectionsContext context, CurrentAccess now, IReadOnlyList<HomeTeam> decideTeams,
        IReadOnlyDictionary<int, TeamCareList> careByTeam, HomeRowBuilder builder, LoadedCare loaded, PersonNames names,
        FieldAccessScope scope, DateOnly today, CancellationToken cancellationToken)
    {
        var waiting = decideTeams.Select(t =>
        {
            var care = careByTeam[t.TeamId];
            var rows = t.Type == TeamType.Standing
                ? TeamCare.HouseholdsWithNoCaregiver(loaded.Snapshot, care.Rows)
                : TeamCare.NoOneGoing(care.Rows);
            return new HomeTeamWaiting(t, rows.Count, rows.Take(WaitingGroupRows).Select(builder.Build).ToList());
        }).ToList();

        return new HomeToDecide(
            waiting,
            await ReviewsAsync(context, loaded, names, scope, today, cancellationToken),
            await UncoveredAsync(context, loaded, names, today, cancellationToken),
            now.IsAdmin ? await ImportAsync(context, names, today, cancellationToken) : null);
    }

    private static async Task<IReadOnlyList<HomeReview>> ReviewsAsync(
        ChurchConnectionsContext context, LoadedCare loaded, PersonNames names, FieldAccessScope scope, DateOnly today, CancellationToken cancellationToken)
    {
        var reviews = CircumstanceReviews.UpForReview(loaded.Snapshot, loaded.FineTuning, today);
        var typeOf = loaded.Snapshot.Circumstances.ToDictionary(c => c.Id, c => c.CircumstanceTypeId);
        var types = await context.CircumstanceTypes.IncludingDeleted().AsNoTracking()
            .ToDictionaryAsync(t => t.Id, t => (t.Name, t.IsSensitive), cancellationToken);

        // A Circumstance the user may not see at all (the field is hidden for that Person) is not listed, and so does not
        // name the Person: the People page counts only the ones it may show, and Home agrees.
        return reviews
            .Select(r =>
            {
                var typeId = typeOf[r.CircumstanceId];
                var (typeName, sensitive) = types[typeId];
                return new HomeReview(r.PersonId, names.PersonName(r.PersonId), scope.For(r.PersonId).Circumstance(typeId, typeName, sensitive), r.ReviewDate, r.DaysUntilReview);
            })
            .Where(r => r.Circumstance is not null)
            .ToList();
    }

    private static async Task<IReadOnlyList<HomeUncovered>> UncoveredAsync(
        ChurchConnectionsContext context, LoadedCare loaded, PersonNames names, DateOnly today, CancellationToken cancellationToken)
    {
        var ids = RuleCoverage.Uncovered(loaded.Snapshot, today);
        var statuses = await context.Persons.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, Status = p.MembershipStatus!.Name })
            .ToDictionaryAsync(p => p.Id, p => p.Status, cancellationToken);
        return ids.Where(statuses.ContainsKey).Select(id => new HomeUncovered(id, names.PersonName(id), statuses[id])).ToList();
    }

    private static async Task<HomeImport> ImportAsync(ChurchConnectionsContext context, PersonNames names, DateOnly today, CancellationToken cancellationToken)
    {
        var reminderDays = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.ImportReminderDays).SingleAsync(cancellationToken);
        var last = await context.ImportRuns.AsNoTracking().OrderByDescending(r => r.RanAt).ThenByDescending(r => r.Id)
            .Select(r => new { r.Id, r.RanAt }).FirstOrDefaultAsync(cancellationToken);
        if (last is null)
        {
            return new HomeImport([], null, null, reminderDays, true);
        }

        var flags = await context.ImportFlags.AsNoTracking()
            .Where(f => f.ImportRunId == last.Id && f.ClearedAt == null)
            .OrderBy(f => f.Id)
            .Select(f => new { f.PersonId, f.Description })
            .ToListAsync(cancellationToken);
        var ranOn = DateOnly.FromDateTime(last.RanAt.UtcDateTime);
        var days = today.DayNumber - ranOn.DayNumber;
        return new HomeImport(
            flags.Where(f => names.Knows(f.PersonId)).Select(f => new HomeFlagged(f.PersonId, names.PersonName(f.PersonId), f.Description)).ToList(),
            ranOn, days, reminderDays, days > reminderDays);
    }
}
