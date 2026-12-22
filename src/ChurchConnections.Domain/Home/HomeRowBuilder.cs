using ChurchConnections.Abstractions.Home;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Home;

/// <summary>
/// Turns the rules module's <see cref="CareRow"/>s into the <see cref="HomeRow"/>s Home returns: it adds names, the
/// Rule's name and a Need's text, and passes every Reason through <see cref="FieldAccess"/> before it leaves Domain.
/// State, Lateness and who is going are never worked out here; they are the module's.
/// </summary>
internal sealed class HomeRowBuilder
{
    private readonly DateOnly today;
    private readonly FieldAccessScope scope;
    private readonly PersonNames names;
    private readonly IReadOnlyDictionary<int, HomeTeam> teams;
    private readonly Dictionary<int, string> ruleNames;
    private readonly Dictionary<int, (Need Need, string ReasonName, bool ReasonSensitive)> needs;

    private HomeRowBuilder(
        DateOnly today, FieldAccessScope scope, PersonNames names, IReadOnlyDictionary<int, HomeTeam> teams,
        Dictionary<int, string> ruleNames, Dictionary<int, (Need, string, bool)> needs)
    {
        this.today = today;
        this.scope = scope;
        this.names = names;
        this.teams = teams;
        this.ruleNames = ruleNames;
        this.needs = needs;
    }

    /// <summary>Loads what the given rows need beyond the module's answer: Rule names and the Needs with their Reasons.</summary>
    /// <param name="context">The context to read with.</param>
    /// <param name="rows">Every row that may be built.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="scope">The privacy scope for the read.</param>
    /// <param name="names">The names of Persons and Households.</param>
    /// <param name="teams">The Teams by identifier.</param>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>The builder.</returns>
    public static async Task<HomeRowBuilder> LoadAsync(
        ChurchConnectionsContext context, IReadOnlyCollection<CareRow> rows, DateOnly today, FieldAccessScope scope, PersonNames names,
        IReadOnlyDictionary<int, HomeTeam> teams, CancellationToken cancellationToken)
    {
        var ruleIds = rows.Where(r => r.RuleId is not null).Select(r => r.RuleId!.Value).Distinct().ToList();
        var ruleNames = await context.Rules.IncludingDeleted().AsNoTracking()
            .Where(r => ruleIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

        var needIds = rows.Where(r => r.NeedId is not null).Select(r => r.NeedId!.Value).Distinct().ToList();
        var needEntities = await context.Needs.AsNoTracking().Where(n => needIds.Contains(n.Id)).ToListAsync(cancellationToken);
        var reasons = await context.Reasons.IncludingDeleted().AsNoTracking().ToDictionaryAsync(r => r.Id, cancellationToken);
        var needs = needEntities.ToDictionary(n => n.Id, n => (n, reasons[n.ReasonId].Name, reasons[n.ReasonId].IsSensitive));

        return new HomeRowBuilder(today, scope, names, teams, ruleNames, needs);
    }

    /// <summary>Builds the row Home returns.</summary>
    /// <param name="row">The module's row.</param>
    /// <returns>The row, with Reasons passed through field privacy.</returns>
    public HomeRow Build(CareRow row)
    {
        var isHousehold = row.Subject.Unit == Unit.Household;
        var members = isHousehold ? names.MembersOf(row.Subject.Id) : [row.Subject.Id];
        var personId = members.Count > 0 ? members[0] : row.Subject.Id;
        var name = isHousehold ? names.HouseholdName(row.Subject.Id) : names.PersonName(row.Subject.Id);
        var team = teams[row.TeamId];
        var standing = row.GoingSource == GoingSource.StandingAssignment;
        var assigned = row.GoingSource == GoingSource.Assignment;

        if (row.NeedId is { } needId)
        {
            var (need, reasonName, sensitive) = needs[needId];
            var reading = scope.For(need.PersonId).Need(need.ReasonId, reasonName, sensitive, need.Text);
            return new HomeRow(
                row.Subject.Id, false, name, personId, team, standing, assigned, true, null, null, null, need.Id, reading.Text,
                reading.Reason, null, today.DayNumber - need.RaisedOn.DayNumber);
        }

        return new HomeRow(
            row.Subject.Id, isHousehold, name, personId, team, standing, assigned, false, row.State!.State, row.RuleId,
            row.RuleId is { } ruleId ? ruleNames.GetValueOrDefault(ruleId) : null, null, null, null, row.State.DaysUntilDue, null);
    }
}
