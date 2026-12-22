using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareSheet;

/// <summary>
/// Everything an entry on the Care sheet shows that the rules module does not decide, loaded once for all the rows that
/// print: names, Rules' names, Needs, the Connections for each Timeline, and which Reasons and Circumstance types are
/// Sensitive. Built with <see cref="LoadAsync"/>; each entry is then made with <see cref="Entry"/>.
/// </summary>
/// <remarks>
/// Every read here goes through the <see cref="FieldAccessScope"/> for <see cref="FieldContext.Print"/>. Sensitive Reasons
/// and Circumstances print as their neutral label for every reader, whatever the Team Coordinator column says: the sheet
/// is made to be left on a table.
/// </remarks>
internal sealed class CareSheetDetails
{
    private readonly DateOnly today;
    private readonly DateOnly timelineStart;
    private readonly FieldAccessScope scope;
    private readonly CareSnapshot snapshot;
    private readonly PersonNames names;
    private readonly IReadOnlyDictionary<int, PersonName> persons;
    private readonly IReadOnlyDictionary<int, string> householdNames;
    private readonly IReadOnlyDictionary<int, Kind> kinds;
    private readonly IReadOnlyDictionary<int, bool> reasonSensitive;
    private readonly IReadOnlyDictionary<int, (string Name, bool Sensitive)> reasons;
    private readonly IReadOnlyDictionary<int, bool> circumstanceTypeSensitive;
    private readonly IReadOnlyDictionary<int, string> ruleNames;
    private readonly IReadOnlyDictionary<int, Need> needs;
    private readonly IReadOnlyList<Connection> connections;

    private CareSheetDetails(
        DateOnly today, DateOnly timelineStart, FieldAccessScope scope, CareSnapshot snapshot, PersonNames names,
        IReadOnlyDictionary<int, PersonName> persons, IReadOnlyDictionary<int, string> householdNames, IReadOnlyDictionary<int, Kind> kinds,
        IReadOnlyDictionary<int, (string Name, bool Sensitive)> reasons, IReadOnlyDictionary<int, bool> circumstanceTypeSensitive,
        IReadOnlyDictionary<int, string> ruleNames, IReadOnlyDictionary<int, Need> needs, IReadOnlyList<Connection> connections)
    {
        this.today = today;
        this.timelineStart = timelineStart;
        this.scope = scope;
        this.snapshot = snapshot;
        this.names = names;
        this.persons = persons;
        this.householdNames = householdNames;
        this.kinds = kinds;
        this.reasons = reasons;
        reasonSensitive = reasons.ToDictionary(r => r.Key, r => r.Value.Sensitive);
        this.circumstanceTypeSensitive = circumstanceTypeSensitive;
        this.ruleNames = ruleNames;
        this.needs = needs;
        this.connections = connections;
    }

    /// <summary>The short name of a Person, for the Last visit and Going columns.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>For example "B. Yarrowby", or "Someone" for a Person no longer in the directory.</returns>
    public string ShortName(int personId) =>
        persons.TryGetValue(personId, out var p) ? CareSheetWording.ShortName(p.FirstName, p.LastName) : "Someone";

    /// <summary>The full name of a Person.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>For example "Ben Yarrowby".</returns>
    public string PersonName(int personId) => names.PersonName(personId);

    /// <summary>Loads the details for the rows that print.</summary>
    /// <param name="context">The context to read with.</param>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="rows">Every row that will print an entry.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="timelineMonths">The Timeline length from Settings.</param>
    /// <param name="scope">The caller's field privacy for print.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The details.</returns>
    public static async Task<CareSheetDetails> LoadAsync(
        ChurchConnectionsContext context, CareSnapshot snapshot, IReadOnlyList<CareRow> rows, DateOnly today, int timelineMonths,
        FieldAccessScope scope, CancellationToken cancellationToken)
    {
        var persons = (await context.Persons.AsNoTracking()
                .Select(p => new PersonName(p.Id, p.HouseholdId, p.FirstName, p.LastName))
                .ToListAsync(cancellationToken))
            .ToDictionary(p => p.Id);
        var householdNames = await context.Households.AsNoTracking().ToDictionaryAsync(h => h.Id, h => h.Name, cancellationToken);
        var names = new PersonNames(persons, householdNames);

        var visitees = rows.SelectMany(r => VisiteesOf(names, r.Subject)).Distinct().ToList();
        var kinds = await context.Kinds.IncludingDeleted().AsNoTracking().ToDictionaryAsync(k => k.Id, cancellationToken);
        var reasons = await context.Reasons.IncludingDeleted().AsNoTracking().ToDictionaryAsync(r => r.Id, r => (r.Name, r.IsSensitive), cancellationToken);
        var types = await context.CircumstanceTypes.IncludingDeleted().AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.IsSensitive, cancellationToken);

        var ruleIds = rows.Where(r => r.RuleId is not null).Select(r => r.RuleId!.Value).Distinct().ToList();
        var ruleNames = await context.Rules.IncludingDeleted().AsNoTracking().Where(r => ruleIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

        var needIds = rows.Where(r => r.NeedId is not null).Select(r => r.NeedId!.Value).Distinct().ToList();
        var needs = await context.Needs.AsNoTracking().Where(n => needIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, cancellationToken);

        var connections = await context.Connections.AsNoTracking().Include(c => c.Visitees)
            .Where(c => c.Visitees.Any(v => visitees.Contains(v.PersonId)) && c.Date <= today)
            .AsSplitQuery().OrderBy(c => c.Date).ThenBy(c => c.Id).ToListAsync(cancellationToken);

        return new CareSheetDetails(
            today, today.AddMonths(-timelineMonths), scope, snapshot, names, persons, householdNames, kinds, reasons, types, ruleNames, needs, connections);
    }

    /// <summary>The Kinds the legend names: every Kind in use, and any retired Kind that has a mark on these sheets.</summary>
    /// <param name="marks">Every mark printed.</param>
    /// <returns>The Kinds in the church's order.</returns>
    public IReadOnlyList<PrintedKind> LegendKinds(IEnumerable<PrintedMark> marks)
    {
        var used = marks.Select(m => m.KindName).ToHashSet();
        return kinds.Values
            .Where(k => !k.IsDeleted || used.Contains(k.Name))
            .OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new PrintedKind(k.Name, k.Picture, k.Color))
            .ToList();
    }

    /// <summary>Makes the entry for one row.</summary>
    /// <param name="row">The module's row.</param>
    /// <param name="suggestion">The Suggestion's Caregiver, or <see langword="null"/>.</param>
    /// <param name="showGoing">Whether the sheet has a Going column; if not the entry names no one going.</param>
    /// <returns>The entry.</returns>
    public PrintedEntry Entry(CareRow row, int? suggestion, bool showGoing)
    {
        var visitees = VisiteesOf(names, row.Subject);
        var isHousehold = row.Subject.Unit == Unit.Household;
        var mine = connections.Where(c => c.Visitees.Any(v => visitees.Contains(v.PersonId))).ToList();

        var timeline = mine.Where(c => c.Date >= timelineStart)
            .Select(c => new PrintedMark(c.Date, kinds[c.KindId].Name, kinds[c.KindId].Picture, kinds[c.KindId].Color, c.Outcome))
            .ToList();

        // The last Connection that counted toward the Rule. A Need has no Rule, so it shows the most recent completed
        // Connection of any Kind with that Person.
        PrintedLastVisit? lastVisit = null;
        if (row.State?.Last is { } counted)
        {
            lastVisit = new PrintedLastVisit(ShortName(counted.CaregiverId), counted.Date);
        }
        else if (row.NeedId is not null && mine.LastOrDefault(c => c.Outcome == Outcome.Completed) is { } latest)
        {
            lastVisit = new PrintedLastVisit(ShortName(latest.CaregiverId), latest.Date);
        }

        var late = row.Rank is CareRank.Need or CareRank.Overdue;
        return new PrintedEntry(
            row.Key,
            isHousehold ? householdNames.GetValueOrDefault(row.Subject.Id, "A") : names.PersonName(row.Subject.Id),
            isHousehold,
            WhyOf(row, visitees),
            CareSheetWording.When(row, today),
            late,
            lastVisit,
            showGoing && row.GoingCaregiverId is { } going ? ShortName(going) : null,
            showGoing && row.GoingCaregiverId is null && suggestion is { } suggested ? ShortName(suggested) : null,
            timeline);
    }

    /// <summary>
    /// The Why text: the Rule's name or the Need's text, or the neutral label when a Reason or Circumstance behind it is
    /// Sensitive, or <see langword="null"/> when the field a Sensitive item belongs to may not be printed or seen. The
    /// label is unconditional: an Admin and a Team's Coordinator get it as a Viewer does.
    /// </summary>
    private string? WhyOf(CareRow row, IReadOnlyList<int> visitees)
    {
        var access = scope.For(visitees);
        if (row.NeedId is { } needId)
        {
            var need = needs[needId];
            var (name, _) = reasons[need.ReasonId];
            if (!reasonSensitive.GetValueOrDefault(need.ReasonId))
            {
                return access.Need(need.ReasonId, name, reasonIsSensitive: false, need.Text).Text;
            }

            // Paper is stricter than the screen: a Sensitive Need prints as the neutral label for every reader.
            return access.Reason(need.ReasonId, name, isSensitive: true) is null ? null : LabelledItem.NeutralLabel;
        }

        var rule = snapshot.Rules.Single(r => r.Id == row.RuleId);
        var sensitiveReason = rule.AcceptedReasonIds.FirstOrDefault(id => reasonSensitive.GetValueOrDefault(id), -1);
        var sensitiveType = rule.CoveredCircumstanceTypeIds.FirstOrDefault(id => circumstanceTypeSensitive.GetValueOrDefault(id), -1);
        if (sensitiveReason == -1 && sensitiveType == -1)
        {
            return ruleNames[rule.Id];
        }

        // Each Sensitive source is checked against its own field: if the sheet may not print that field the Why is
        // withheld; otherwise it is the neutral label, whoever is asking.
        var reasonShown = sensitiveReason == -1 || access.Reason(sensitiveReason, reasons[sensitiveReason].Name, isSensitive: true) is not null;
        var circumstanceShown = sensitiveType == -1 || access.Circumstance(sensitiveType, string.Empty, isSensitive: true) is not null;
        return reasonShown && circumstanceShown ? LabelledItem.NeutralLabel : null;
    }

    private static IReadOnlyList<int> VisiteesOf(PersonNames names, CareSubject subject) =>
        subject.Unit == Unit.Household ? names.MembersOf(subject.Id) : [subject.Id];
}
