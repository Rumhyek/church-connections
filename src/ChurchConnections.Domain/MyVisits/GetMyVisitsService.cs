using System.Globalization;
using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.MyVisits;

/// <summary>
/// Gets a Standing Team's My visits page. Whose list a row is on, its rank, its counts and the pace come from
/// <see cref="StandingVisits"/> and are never worked out here; this Service adds the names, the Timeline and the
/// Circumstances, and passes every Reason and Circumstance through <see cref="FieldAccess"/> before it leaves Domain.
/// It writes nothing: saving a visit is <see cref="ILogConnectionService"/>'s. See <see cref="IGetMyVisitsService"/>.
/// </summary>
/// <remarks>
/// Row details are loaded by the same <see cref="DetailLoader"/> that serves the Committee Care list, so a row's
/// Circumstances, Timeline and Need read the same on both pages.
/// </remarks>
/// <param name="contexts">Makes the context that reads names, Rules and Connections.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may see Care lists.</param>
/// <param name="fieldAccess">Makes the privacy scope for the read.</param>
/// <param name="timelineLength">Reads the Timeline length from Settings.</param>
/// <param name="time">The clock.</param>
public sealed class GetMyVisitsService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
    IGetTimelineLengthService timelineLength,
    TimeProvider time) : IGetMyVisitsService
{
    private const string NoCaregiverName = "No Caregiver yet";

    /// <inheritdoc />
    public async Task<TeamVisits> GetAsync(int teamId, int? caregiverId = null, IReadOnlyCollection<string>? keepRowKeys = null, CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeCareLists, cancellationToken);
        var now = await access.RequireAsync(cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Screen, cancellationToken);

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var snapshot = loaded.Snapshot;
        var today = ChurchDay.Today(time);
        var team = snapshot.Teams.FirstOrDefault(t => t.Id == teamId);
        if (team is null || team.Type != TeamType.Standing)
        {
            throw new ArgumentException("The Team is not one of the church's Standing Teams.", nameof(teamId));
        }

        var lists = StandingVisits.Build(snapshot, loaded.FineTuning, today, teamId);
        var kept = KeepNeedsClosedToday(snapshot, teamId, today, keepRowKeys ?? []);

        var mayAct = now.CanActForTeam(teamId);
        var ownId = now.PersonId is { } me && team.CaregiverIds.Contains(me) ? me : (int?)null;
        var mainId = mayAct && caregiverId is { } asked && team.CaregiverIds.Contains(asked) ? asked : ownId;

        var allRows = lists.Caregivers.SelectMany(c => c.Rows).Concat(lists.NoCaregiver?.Rows ?? []).Concat(kept.SelectMany(k => k.Rows)).ToList();

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var months = await timelineLength.GetAsync(cancellationToken);
        var names = await LoadNamesAsync(context, allRows, cancellationToken);
        var detail = await DetailLoader.LoadAsync(context, snapshot, allRows, today, months, scope, names, cancellationToken);
        var rules = await LoadRulesAsync(context, allRows, cancellationToken);
        var teamName = await context.Teams.Where(t => t.Id == teamId).Select(t => t.Name).SingleAsync(cancellationToken);

        MyVisitsList Make(int? id, CaregiverVisits? visits)
        {
            var closed = kept.Where(k => k.CaregiverId == id).SelectMany(k => k.Rows).ToList();
            var rows = (visits?.Rows ?? []).Concat(closed).Select(r => MakeRow(r, closed.Contains(r), snapshot, today, detail, names, rules)).ToList();
            var pace = visits?.Pace is { } p
                ? new MyVisitsPace(
                    p.Held, p.PersonCount == 0, p.HouseholdCount == 0,
                    rows.Where(r => r.Rule is not null).All(r => r.Rule!.IsVisit), p.ConnectionsPerYear, p.DaysBetween)
                : null;
            var counts = new MyVisitsCounts(visits?.NeedCount ?? 0, visits?.OverdueCount ?? 0, visits?.DueSoonCount ?? 0, visits?.CurrentCount ?? 0);
            return new MyVisitsList(id, id is { } person ? names.PersonName(person) : NoCaregiverName, counts, pace, rows);
        }

        var all = lists.Caregivers.Select(c => Make(c.CaregiverId, c)).ToList();
        var nobody = lists.NoCaregiver is not null || kept.Any(k => k.CaregiverId is null) ? Make(null, lists.NoCaregiver) : null;

        return new TeamVisits(
            teamId, teamName, today.ToString("MMMM yyyy", CultureInfo.InvariantCulture), mayAct,
            all.FirstOrDefault(l => l.CaregiverId == mainId), mainId is not null && mainId == ownId,
            all.Where(l => l.CaregiverId != mainId).ToList(), nobody,
            months, today, snapshot.Rules.Count(r => r.TeamId == teamId && !r.IsDeleted), ownId is not null, mayAct);
    }

    private sealed record KeptNeeds(int? CaregiverId, IReadOnlyList<CareRow> Rows);

    /// <summary>
    /// The Needs the page already holds that a completed Connection made today has since closed, each placed on the list
    /// of whoever holds that Person, so the row stays and says "Logged today" instead of vanishing.
    /// </summary>
    private static List<KeptNeeds> KeepNeedsClosedToday(CareSnapshot snapshot, int teamId, DateOnly today, IReadOnlyCollection<string> keep)
    {
        var wanted = keep.ToHashSet();
        var open = CareNeeds.OpenNeeds(snapshot, today).Select(n => n.Id).ToHashSet();
        var closedToday = snapshot.Needs
            .Where(n => n.TeamId == teamId && wanted.Contains($"need:{n.Id}") && !open.Contains(n.Id)
                && snapshot.Connections.Any(c => c.NeedId == n.Id && c.Outcome == Outcome.Completed && !c.IsDeleted && c.Date == today))
            .Select(n =>
            {
                var holder = StandingVisits.CaregiverOfPerson(snapshot, teamId, n.PersonId);
                return (holder, row: new CareRow(
                    teamId, CareRank.Need, null, n.Id, CareSubject.OfPerson(n.PersonId), null, n.RaisedOn, holder,
                    holder is null ? GoingSource.NoOne : GoingSource.StandingAssignment));
            })
            .ToList();
        return closedToday.GroupBy(c => c.holder).Select(g => new KeptNeeds(g.Key, g.Select(c => c.row).ToList())).ToList();
    }

    private static MyVisitsRow MakeRow(
        CareRow row, bool closedNeed, CareSnapshot snapshot, DateOnly today, DetailLoader detail, PersonNames names, IReadOnlyDictionary<int, RuleWords> rules)
    {
        var loggedToday = closedNeed || (row.State?.Last is { } last && last.Date == today);
        var committee = detail.Build(row, null, 0, loggedToday);

        var rule = row.RuleId is { } ruleId ? rules[ruleId] : null;
        var visitees = row.Subject.Unit == Unit.Household ? names.MembersOf(row.Subject.Id) : [row.Subject.Id];
        return new MyVisitsRow(
            row.Key, committee.Target, committee.Subject, committee.Need,
            rule is null ? null : new MyVisitsRule(rule.Id, committee.Rule!.Name, committee.Rule.Sentence, rule.KindNames, rule.IsVisit),
            row.State?.State, row.State?.Due, row.State?.DaysUntilDue, row.State?.Lateness,
            row.State?.Last is { } counted ? new MyVisitsLastVisit(counted.Date, counted.CaregiverId, names.PersonName(counted.CaregiverId)) : null,
            committee.Circumstances, committee.Connections, loggedToday,
            rule is null ? null : new MyVisitsQuickLog(visitees, rule.QuickKindId, rule.QuickReasonId));
    }

    /// <summary>What a Rule's row needs beyond <see cref="CareListRule"/>: its Kinds' names and what a quick log would record.</summary>
    private sealed record RuleWords(int Id, IReadOnlyList<string> KindNames, bool IsVisit, int QuickKindId, int QuickReasonId);

    private static async Task<Dictionary<int, RuleWords>> LoadRulesAsync(ChurchConnectionsContext context, IReadOnlyList<CareRow> rows, CancellationToken cancellationToken)
    {
        var ruleIds = rows.Where(r => r.RuleId is not null).Select(r => r.RuleId!.Value).Distinct().ToList();
        var rules = await context.Rules.AsNoTracking().Include(r => r.AcceptedKinds).Include(r => r.AcceptedReasons)
            .Where(r => ruleIds.Contains(r.Id)).AsSplitQuery().ToListAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking().OrderBy(k => k.SortOrder).ThenBy(k => k.Id).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.AsNoTracking().OrderBy(r => r.SortOrder).ThenBy(r => r.Id).ToListAsync(cancellationToken);

        // The defaults the Log form pre-fills for the same Rule: the first accepted Kind and Reason in the church's order,
        // and otherwise the first Reason that is not Sensitive.
        return rules.ToDictionary(
            r => r.Id,
            r =>
            {
                var accepted = kinds.Where(k => r.AcceptedKinds.Any(a => a.KindId == k.Id)).ToList();
                var reasonId = reasons.FirstOrDefault(x => r.AcceptedReasons.Any(a => a.ReasonId == x.Id))?.Id
                    ?? (reasons.FirstOrDefault(x => !x.IsSensitive) ?? reasons[0]).Id;
                var names = accepted.Select(k => k.Name).ToList();
                return new RuleWords(r.Id, names, names is ["Visit"], (accepted.FirstOrDefault() ?? kinds[0]).Id, reasonId);
            });
    }

    private static async Task<PersonNames> LoadNamesAsync(ChurchConnectionsContext context, IReadOnlyList<CareRow> rows, CancellationToken cancellationToken)
    {
        var persons = await context.Persons.AsNoTracking()
            .Select(p => new PersonName(p.Id, p.HouseholdId, p.FirstName, p.LastName))
            .ToListAsync(cancellationToken);
        var householdIds = rows.Where(r => r.Subject.Unit == Unit.Household).Select(r => r.Subject.Id).Distinct().ToList();
        var households = await context.Households.AsNoTracking().Where(h => householdIds.Contains(h.Id)).ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        return new PersonNames(persons.ToDictionary(p => p.Id), households);
    }
}
