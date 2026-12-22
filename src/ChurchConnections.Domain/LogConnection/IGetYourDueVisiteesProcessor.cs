using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// Lists the Persons whose rows are the caller's: Need, Overdue or Due soon rows on which the caller is the one going,
/// most urgent first, one entry per Person. It is the list under the empty Visitee search.
/// </summary>
/// <remarks>Implemented by <see cref="GetYourDueVisiteesProcessor"/>. The rows come from <see cref="TeamCare"/>; nothing here works out a state.</remarks>
public interface IGetYourDueVisiteesProcessor
{
    /// <summary>The most Persons listed. The prototype shows six.</summary>
    const int Limit = 6;

    /// <summary>Lists the caller's due Persons.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="care">The church's data for the rules module.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="callerPersonId">The caller's Person, or <see langword="null"/> when the Login is linked to none, in which case nothing is theirs.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Up to <see cref="Limit"/> Persons.</returns>
    Task<IReadOnlyList<LogDueVisitee>> GetAsync(ChurchConnectionsContext context, LoadedCare care, DateOnly today, int? callerPersonId, CancellationToken cancellationToken = default);
}

/// <summary>Lists the caller's due Persons. See <see cref="IGetYourDueVisiteesProcessor"/>.</summary>
public sealed class GetYourDueVisiteesProcessor : IGetYourDueVisiteesProcessor
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<LogDueVisitee>> GetAsync(
        ChurchConnectionsContext context, LoadedCare care, DateOnly today, int? callerPersonId, CancellationToken cancellationToken = default)
    {
        if (callerPersonId is not { } me)
        {
            return [];
        }

        var snapshot = care.Snapshot;
        var mine = snapshot.Teams
            .SelectMany(team => TeamCare.Build(snapshot, care.FineTuning, today, team.Id).Rows)
            .Where(row => row.Rank != CareRank.Current && row.GoingCaregiverId == me)
            .OrderBy(row => row.Rank)
            .ThenByDescending(row => row.State?.Lateness ?? 0)
            .ThenBy(row => row.State?.Due)
            .ThenBy(row => row.RuleId ?? 0)
            .ThenBy(row => row.NeedId ?? 0)
            .ToList();

        // A Household row is logged through one of its Persons: the first.
        var householdMembers = snapshot.Persons.Where(p => !p.IsDeleted).ToLookup(p => p.HouseholdId);
        int PersonOf(CareRow row) => row.Subject.Unit == Unit.Household
            ? householdMembers[row.Subject.Id].Min(p => p.Id)
            : row.Subject.Id;

        var chosen = mine
            .Where(row => row.Subject.Unit != Unit.Household || householdMembers[row.Subject.Id].Any())
            .DistinctBy(PersonOf)
            .Take(IGetYourDueVisiteesProcessor.Limit)
            .ToList();
        if (chosen.Count == 0)
        {
            return [];
        }

        var personIds = chosen.Select(PersonOf).ToList();
        var people = await context.Persons.Where(p => personIds.Contains(p.Id))
            .Select(p => new { p.Id, Name = p.FirstName + " " + p.LastName, Household = p.Household!.Name })
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        var teamNames = await context.Teams.ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);

        return chosen
            .Where(row => people.ContainsKey(PersonOf(row)))
            .Select(row =>
            {
                var person = people[PersonOf(row)];
                return new LogDueVisitee(
                    PersonOf(row), person.Name, person.Household, row.RuleId, row.NeedId,
                    row.State?.State, row.State?.DaysUntilDue, row.TeamId, teamNames.GetValueOrDefault(row.TeamId, ""));
            })
            .ToList();
    }
}
