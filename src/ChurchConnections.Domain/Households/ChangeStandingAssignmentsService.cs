using ChurchConnections.Abstractions.Households;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Households;

/// <summary>
/// Changes who holds Households on a Standing Team, all or nothing. A Standing assignment that is replaced is ended
/// (<see cref="StandingAssignment.IsDeleted"/>), not erased, and a new one begins today, so the audit table records both
/// and Undo is one more change. Only the Households and their Caregivers change: no Connection, due date or state is
/// touched, because states are computed from the Rules and completed Connections. See <see cref="IChangeStandingAssignmentsService"/>.
/// </summary>
/// <remarks>
/// The change runs in a transaction holding a per-Team PostgreSQL advisory lock, so two Coordinators who open the page at
/// once cannot both pass the "still held by the Caregiver expected" check. The check is the control: nothing in the list
/// is applied unless every Household is still as the caller saw it.
/// </remarks>
/// <param name="teams">Checks the caller and loads the Team.</param>
/// <param name="contexts">Makes the context.</param>
/// <param name="time">The clock.</param>
public sealed class ChangeStandingAssignmentsService(
    ILoadStandingTeamProcessor teams,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    TimeProvider time) : IChangeStandingAssignmentsService
{
    /// <summary>Tells one PostgreSQL advisory lock from any other kind; the second number is the Team.</summary>
    private const int StandingLockKind = 1809;

    /// <inheritdoc />
    public async Task<StandingChangeResult> ChangeAsync(int teamId, IReadOnlyList<StandingChange> changes, CancellationToken cancellationToken = default)
    {
        var team = await teams.LoadAsync(teamId, cancellationToken);
        if (changes.Select(c => c.HouseholdId).Distinct().Count() != changes.Count)
        {
            throw new ArgumentException("A Household may be named once.", nameof(changes));
        }

        var covered = team.Rows.Select(r => r.HouseholdId).ToHashSet();
        if (changes.Any(c => !covered.Contains(c.HouseholdId) || (c.NewCaregiverId is { } to && !team.CaregiverIds.Contains(to))))
        {
            return Refused(StandingChangeOutcome.NotOnTeam, []);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({StandingLockKind}, {teamId})", cancellationToken);

        var householdIds = changes.Select(c => c.HouseholdId).ToList();
        var current = (await context.StandingAssignments
                .Where(s => s.TeamId == teamId && s.PersonId == null && s.HouseholdId != null && householdIds.Contains(s.HouseholdId.Value))
                .ToListAsync(cancellationToken))
            .ToLookup(s => s.HouseholdId!.Value);

        // A Household whose Caregiver has since left the Team reads as having none, as the page showed it, so it can be given
        // to someone: the kept row of the one who left is ended with the change.
        var notAsExpected = changes
            .Where(c => current[c.HouseholdId].Select(s => team.CaregiverIds.Contains(s.CaregiverId) ? (int?)s.CaregiverId : null).SingleOrDefault() != c.ExpectedCaregiverId)
            .Select(c => c.HouseholdId)
            .ToList();
        if (notAsExpected.Count > 0)
        {
            return Refused(StandingChangeOutcome.NotAsExpected, notAsExpected);
        }

        var made = changes.Where(c => c.ExpectedCaregiverId != c.NewCaregiverId).ToList();
        foreach (var ended in made.SelectMany(c => current[c.HouseholdId]))
        {
            ended.IsDeleted = true;
        }

        // The old rows are ended first and saved on their own: the one-open-row-per-Household index would otherwise see the new row first.
        await context.SaveChangesAsync(cancellationToken);

        var today = ChurchDay.Today(time);
        foreach (var change in made.Where(c => c.NewCaregiverId is not null))
        {
            context.StandingAssignments.Add(new StandingAssignment
            {
                TeamId = teamId, CaregiverId = change.NewCaregiverId!.Value, HouseholdId = change.HouseholdId, BeganOn = today,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new StandingChangeResult(
            StandingChangeOutcome.Applied,
            made.Select(c => new StandingChange(c.HouseholdId, c.NewCaregiverId, c.ExpectedCaregiverId)).ToList(),
            []);
    }

    private static StandingChangeResult Refused(StandingChangeOutcome outcome, IReadOnlyList<int> householdIds) => new(outcome, [], householdIds);
}
