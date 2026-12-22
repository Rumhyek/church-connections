using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// Everything a Care list row shows that the rules module does not decide, loaded once for all rows: Circumstances,
/// Connections for the Timeline, Rules' words, Needs. Built with <see cref="LoadAsync"/>; each row is then made with
/// <see cref="Build"/>. Reasons and Circumstances pass through <see cref="FieldAccess"/> here.
/// </summary>
internal sealed class DetailLoader
{
    private readonly DateOnly today;
    private readonly DateOnly timelineStart;
    private readonly FieldAccessScope scope;
    private readonly PersonNames names;
    private readonly Dictionary<int, Kind> kinds;
    private readonly Dictionary<int, (string Name, bool Sensitive)> circumstanceTypes;
    private readonly Dictionary<int, List<Circumstance>> circumstancesByPerson;
    private readonly List<Connection> connections;
    private readonly Dictionary<int, CareListRule> rules;
    private readonly Dictionary<int, (Need Need, string ReasonName, bool ReasonSensitive)> needs;

    private DetailLoader(
        DateOnly today, DateOnly timelineStart, FieldAccessScope scope, PersonNames names, Dictionary<int, Kind> kinds,
        Dictionary<int, (string, bool)> circumstanceTypes, Dictionary<int, List<Circumstance>> circumstancesByPerson,
        List<Connection> connections, Dictionary<int, CareListRule> rules, Dictionary<int, (Need, string, bool)> needs)
    {
        this.today = today;
        this.timelineStart = timelineStart;
        this.scope = scope;
        this.names = names;
        this.kinds = kinds;
        this.circumstanceTypes = circumstanceTypes;
        this.circumstancesByPerson = circumstancesByPerson;
        this.connections = connections;
        this.rules = rules;
        this.needs = needs;
    }

    /// <summary>Loads the details for a set of rows.</summary>
    public static async Task<DetailLoader> LoadAsync(
        ChurchConnectionsContext context, CareSnapshot snapshot, IReadOnlyList<CareRow> rows, DateOnly today, int timelineMonths,
        FieldAccessScope scope, PersonNames names, CancellationToken cancellationToken)
    {
        var visitees = rows.SelectMany(r => VisiteesOf(names, r.Subject)).Distinct().ToList();

        var kinds = await context.Kinds.IncludingDeleted().AsNoTracking().ToDictionaryAsync(k => k.Id, cancellationToken);
        var types = await context.CircumstanceTypes.IncludingDeleted().AsNoTracking()
            .ToDictionaryAsync(t => t.Id, t => (t.Name, t.IsSensitive), cancellationToken);

        var circumstances = (await context.Circumstances.AsNoTracking()
                .Where(c => visitees.Contains(c.PersonId) && c.StartDate <= today && (c.EndDate == null || c.EndDate >= today))
                .OrderBy(c => c.Id).ToListAsync(cancellationToken))
            .GroupBy(c => c.PersonId).ToDictionary(g => g.Key, g => g.ToList());

        var connections = await context.Connections.AsNoTracking().Include(c => c.Visitees)
            .Where(c => c.Visitees.Any(v => visitees.Contains(v.PersonId)) && c.Date <= today)
            .AsSplitQuery().OrderBy(c => c.Date).ThenBy(c => c.Id).ToListAsync(cancellationToken);

        var ruleIds = rows.Where(r => r.RuleId is not null).Select(r => r.RuleId!.Value).Distinct().ToList();
        var ruleEntities = await context.Rules.IncludingDeleted().AsNoTracking()
            .Include(r => r.AcceptedKinds).Include(r => r.Team)
            .Where(r => ruleIds.Contains(r.Id)).AsSplitQuery().ToListAsync(cancellationToken);
        var rules = ruleEntities.ToDictionary(
            r => r.Id,
            r => new CareListRule(
                r.Id, r.Name,
                CareListWording.RuleSentence(
                    r.Unit,
                    r.AcceptedKinds.Select(k => kinds.TryGetValue(k.KindId, out var kind) ? kind.Name : "Connection").ToList(),
                    r.Continuity, r.Team!.Name, r.IntervalDays)));

        var needIds = rows.Where(r => r.NeedId is not null).Select(r => r.NeedId!.Value).Distinct().ToList();
        var needEntities = await context.Needs.AsNoTracking().Where(n => needIds.Contains(n.Id)).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.IncludingDeleted().AsNoTracking().ToDictionaryAsync(r => r.Id, cancellationToken);
        var needs = needEntities.ToDictionary(n => n.Id, n => (n, reasons[n.ReasonId].Name, reasons[n.ReasonId].IsSensitive));

        return new DetailLoader(today, today.AddMonths(-timelineMonths), scope, names, kinds, types, circumstances, connections, rules, needs);
    }

    /// <summary>Builds one row from the module's row, its Suggestion and who logged it today.</summary>
    public CommitteeCareRow Build(CareRow row, CareListSuggestion? suggestion, int loggedTodayBy, bool wasLogged)
    {
        var visitees = VisiteesOf(names, row.Subject);
        var access = scope.For(visitees);
        var isHousehold = row.Subject.Unit == Unit.Household;

        var subject = new CareListSubject(
            isHousehold,
            isHousehold ? names.HouseholdName(row.Subject.Id) : names.PersonName(row.Subject.Id),
            isHousehold ? visitees.FirstOrDefault() : row.Subject.Id);

        var circumstances = new List<CareListCircumstance>();
        foreach (var person in visitees)
        {
            foreach (var circumstance in circumstancesByPerson.GetValueOrDefault(person) ?? [])
            {
                var (typeName, sensitive) = circumstanceTypes[circumstance.CircumstanceTypeId];
                if (scope.For(person).Circumstance(circumstance.CircumstanceTypeId, typeName, sensitive) is { } item)
                {
                    circumstances.Add(new CareListCircumstance(item, isHousehold ? names.FirstName(person) : null));
                }
            }
        }

        CareListNeed? need = null;
        if (row.NeedId is { } needId)
        {
            var (entity, reasonName, reasonSensitive) = needs[needId];
            var reading = access.Need(entity.ReasonId, reasonName, reasonSensitive, entity.Text);
            need = new CareListNeed(entity.Id, reading.Text, reading.Reason, entity.RaisedOn);
        }

        var mine = connections.Where(c => c.Visitees.Any(v => visitees.Contains(v.PersonId))).ToList();
        var inSpan = mine.Where(c => c.Date >= timelineStart).ToList();
        var marks = inSpan.Select(c => new TimelineMark(
            c.Id, c.Date, kinds[c.KindId].Picture, kinds[c.KindId].Color, kinds[c.KindId].Name, c.Outcome,
            names.PersonName(c.CaregiverId),
            scope.For(c.Visitees.Select(v => v.PersonId)).Mood(c.ArrivalFace, c.DepartureFace, c.MoodEnteredByCaregiver) is not null)).ToList();

        CareListConnectionSummary Summary(Connection c) => new(c.Date, kinds[c.KindId].Name, names.PersonName(c.CaregiverId), c.Outcome);
        var lastCompleted = mine.LastOrDefault(c => c.Outcome == Outcome.Completed);
        var lastAttempt = inSpan.LastOrDefault(c => c.Outcome != Outcome.Completed);

        var going = row.GoingCaregiverId;
        return new CommitteeCareRow(
            row.Key,
            new CareRowTarget(
                row.RuleId,
                row.NeedId is null && row.Subject.Unit == Unit.Person ? row.Subject.Id : null,
                row.NeedId is null && isHousehold ? row.Subject.Id : null,
                row.NeedId),
            subject, need, row.RuleId is { } ruleId ? rules[ruleId] : null,
            row.State?.State, row.State?.Due, row.State?.DaysUntilDue,
            circumstances, marks,
            lastCompleted is null ? null : Summary(lastCompleted),
            lastAttempt is null ? null : Summary(lastAttempt),
            inSpan.Count(c => c.Outcome == Outcome.Completed),
            going, going is { } g ? names.PersonName(g) : null,
            going is null ? suggestion : null,
            wasLogged ? loggedTodayBy : null,
            wasLogged ? names.PersonName(loggedTodayBy) : null);
    }

    private static IReadOnlyList<int> VisiteesOf(PersonNames names, CareSubject subject) =>
        subject.Unit == Unit.Household ? names.MembersOf(subject.Id) : [subject.Id];
}
