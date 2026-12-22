using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// Decides the answers the Log form starts with, in one place, so a due row, a Person's page and a Need all give the same
/// answer. For a correction it reads the Connection's saved values instead.
/// </summary>
/// <remarks>
/// Implemented by <see cref="GetLogPrefillProcessor"/>. The row a Person is logged against comes from
/// <see cref="TeamCare"/>; nothing here works out a state or who is going.
/// </remarks>
public interface IGetLogPrefillProcessor
{
    /// <summary>The row, Rule or Need a new Connection would satisfy, and the Person it is for. <see langword="null"/> when there is no Visitee.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="care">The church's data for the rules module.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="caller">The caller.</param>
    /// <param name="start">Where the user came from. Not a correction.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>What to pre-fill from, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidConnectionException">The Person, Rule or Need does not exist.</exception>
    Task<LogSource?> FindSourceAsync(ChurchConnectionsContext context, LoadedCare care, DateOnly today, CurrentAccess caller, LogStart start, CancellationToken cancellationToken = default);

    /// <summary>Builds the pre-fill of a new Connection.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="source">What to pre-fill from.</param>
    /// <param name="choices">The lists on offer, which the defaults are taken from.</param>
    /// <param name="care">The church's data for the rules module.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="caller">The caller.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The pre-fill.</returns>
    Task<LogPrefill> BuildAsync(
        ChurchConnectionsContext context, LogSource source, LogChoices choices, LoadedCare care, DateOnly today, CurrentAccess caller, CancellationToken cancellationToken = default);
}

/// <summary>Where a new Connection's pre-fill comes from: a Person, and the row, Rule or Need the Connection would satisfy.</summary>
/// <param name="PersonId">The Visitee.</param>
/// <param name="Rule">The Rule the Connection would satisfy, or <see langword="null"/>.</param>
/// <param name="Need">The Need the Connection would satisfy, or <see langword="null"/>.</param>
/// <param name="GoingCaregiverId">The Caregiver going on the row, or <see langword="null"/>.</param>
public sealed record LogSource(int PersonId, RuleInput? Rule, NeedInput? Need, int? GoingCaregiverId);

/// <summary>Decides the form's starting answers. See <see cref="IGetLogPrefillProcessor"/>.</summary>
public sealed class GetLogPrefillProcessor : IGetLogPrefillProcessor
{
    /// <inheritdoc />
    public async Task<LogSource?> FindSourceAsync(
        ChurchConnectionsContext context, LoadedCare care, DateOnly today, CurrentAccess caller, LogStart start, CancellationToken cancellationToken = default)
    {
        var snapshot = care.Snapshot;

        if (start.NeedId is { } needId)
        {
            var need = snapshot.Needs.SingleOrDefault(n => n.Id == needId) ?? throw new InvalidConnectionException("That Need does not exist.");
            var going = snapshot.Assignments.Where(a => !a.IsDeleted && a.NeedId == needId).OrderByDescending(a => a.MadeOn).ThenByDescending(a => a.Id).FirstOrDefault()?.CaregiverId;
            var row = TeamCare.Build(snapshot, care.FineTuning, today, need.TeamId).Rows.FirstOrDefault(r => r.NeedId == needId);
            return new LogSource(need.PersonId, null, need, row?.GoingCaregiverId ?? going);
        }

        // A Household row names no Person: the Visitee is the Household's first.
        var personIdOrNull = start.PersonId
            ?? (start.HouseholdId is { } householdId
                ? snapshot.Persons.Where(p => p.HouseholdId == householdId && !p.IsDeleted).OrderBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefault()
                    ?? throw new InvalidConnectionException("That Household has no one in it.")
                : null);
        if (personIdOrNull is not { } personId)
        {
            return null;
        }

        var person = snapshot.Persons.SingleOrDefault(p => p.Id == personId && !p.IsDeleted) ?? throw new InvalidConnectionException("That Person does not exist.");
        var rows = RowsOf(care, today, person);

        if (start.RuleId is { } ruleId)
        {
            var rule = snapshot.Rules.SingleOrDefault(r => r.Id == ruleId) ?? throw new InvalidConnectionException("That Rule does not exist.");
            var row = rows.FirstOrDefault(r => r.RuleId == ruleId);
            return new LogSource(personId, rule, null, row?.GoingCaregiverId);
        }

        // From a Person's page: a due row assigned to the caller, then the Person's most urgent row.
        var chosen = rows.FirstOrDefault(r => caller.PersonId is not null && r.GoingCaregiverId == caller.PersonId) ?? rows.FirstOrDefault();
        if (chosen is null)
        {
            return new LogSource(personId, null, null, null);
        }

        return chosen.NeedId is { } rowNeedId
            ? new LogSource(personId, null, snapshot.Needs.Single(n => n.Id == rowNeedId), chosen.GoingCaregiverId)
            : new LogSource(personId, snapshot.Rules.Single(r => r.Id == chosen.RuleId), null, chosen.GoingCaregiverId);
    }

    /// <inheritdoc />
    public async Task<LogPrefill> BuildAsync(
        ChurchConnectionsContext context, LogSource source, LogChoices choices, LoadedCare care, DateOnly today, CurrentAccess caller, CancellationToken cancellationToken = default)
    {
        var (visitee, others) = await GetHouseholdAsync(context, source.PersonId, cancellationToken);

        var allowed = choices.Caregivers.SelectMany(g => g.Caregivers).DistinctBy(c => c.PersonId).ToList();
        int? caregiverId = null;
        if (source.GoingCaregiverId is { } going && allowed.Any(c => c.PersonId == going))
        {
            caregiverId = going;
        }
        else if (caller.PersonId is { } me && allowed.Any(c => c.PersonId == me))
        {
            caregiverId = me;
        }

        var kindId = source.Rule is { } rule
            ? choices.Kinds.FirstOrDefault(k => rule.AcceptedKindIds.Contains(k.Id))?.Id
            : null;
        if (kindId is null)
        {
            var defaultKindId = await context.Kinds.Where(k => k.IsDefault).Select(k => (int?)k.Id).FirstOrDefaultAsync(cancellationToken);
            kindId = (choices.Kinds.FirstOrDefault(k => k.Id == defaultKindId) ?? choices.Kinds[0]).Id;
        }

        int reasonId;
        if (source.Need is { } need)
        {
            reasonId = need.ReasonId;
        }
        else
        {
            var accepted = source.Rule is { } r && r.AcceptedReasonIds.Count > 0
                ? choices.Reasons.FirstOrDefault(x => r.AcceptedReasonIds.Contains(x.Id))
                : null;
            // With no Rule or Need there is no Reason to take, so the first ordinary one in the church's order stands in.
            reasonId = (accepted ?? choices.Reasons.FirstOrDefault(x => !x.IsNeutral) ?? choices.Reasons[0]).Id;
        }

        var included = source.Rule?.Unit == Unit.Household ? others.Select(o => o.PersonId).ToList() : [];

        var fixedTeamId = source.Need?.TeamId ?? source.Rule?.TeamId;
        var teamChoices = fixedTeamId is null && caregiverId is { } chosenCaregiver
            ? allowed.First(c => c.PersonId == chosenCaregiver).Teams
            : [];
        int? teamId = fixedTeamId ?? (teamChoices.Count == 1 ? teamChoices[0].TeamId : null);

        return new LogPrefill(
            visitee, others, included, caregiverId, kindId.Value, today, reasonId, Outcome.Completed, null, null, null,
            source.Rule?.Id, source.Need?.Id, teamId, fixedTeamId is not null, fixedTeamId is null ? teamChoices : [], null);
    }

    /// <summary>The Person and the rest of their Household.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="personId">The Visitee.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Visitee and the other members, by identifier.</returns>
    public static async Task<(LogVisitee Visitee, List<LogVisitee> Others)> GetHouseholdAsync(ChurchConnectionsContext context, int personId, CancellationToken cancellationToken)
    {
        var householdId = await context.Persons.Where(p => p.Id == personId).Select(p => (int?)p.HouseholdId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidConnectionException("That Person does not exist.");
        var members = await context.Persons.Where(p => p.HouseholdId == householdId)
            .OrderBy(p => p.Id)
            .Select(p => new LogVisitee(p.Id, p.FirstName, p.FirstName + " " + p.LastName, p.HouseholdId, p.Household!.Name))
            .ToListAsync(cancellationToken);
        return (members.Single(m => m.PersonId == personId), members.Where(m => m.PersonId != personId).ToList());
    }

    // Every row, on every Team, that covers the Person: a Need for them, a Person Rule's row for them, or a Household Rule's row for their Household. Most urgent first.
    private static List<CareRow> RowsOf(LoadedCare care, DateOnly today, PersonInput person) =>
        care.Snapshot.Teams
            .SelectMany(team => TeamCare.Build(care.Snapshot, care.FineTuning, today, team.Id).Rows)
            .Where(row => row.NeedId is not null
                ? row.Subject.Id == person.Id
                : row.Subject.Unit == Unit.Person ? row.Subject.Id == person.Id : row.Subject.Id == person.HouseholdId)
            .OrderBy(row => row.Rank)
            .ThenByDescending(row => row.State?.Lateness ?? 0)
            .ThenBy(row => row.State?.Due)
            .ThenBy(row => row.RuleId ?? 0)
            .ThenBy(row => row.NeedId ?? 0)
            .ToList();
}
