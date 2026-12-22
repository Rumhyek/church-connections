using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// Builds the lists the Log form offers: the church's own Kinds and Reasons without the ones it has retired, the Mood
/// Anchors, whether Notes are on, and the Caregivers the caller may log for, grouped by Team.
/// </summary>
/// <remarks>Implemented by <see cref="GetLogChoicesProcessor"/>. Used by <see cref="GetLogConnectionFormService"/>.</remarks>
public interface IGetLogChoicesProcessor
{
    /// <summary>Builds the lists.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="caller">The caller, who decides which Caregivers are offered.</param>
    /// <param name="sensitiveInFull">Whether the caller sees Sensitive Reasons in full for this Visitee. Without it a Sensitive Reason is its neutral label.</param>
    /// <param name="alsoKindId">A Kind to keep in the list even if retired, because the Connection being corrected still has it.</param>
    /// <param name="alsoReasonId">A Reason to keep in the list even if retired, likewise.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The lists.</returns>
    Task<LogChoices> GetAsync(
        ChurchConnectionsContext context, CurrentAccess caller, bool sensitiveInFull, int? alsoKindId, int? alsoReasonId, CancellationToken cancellationToken = default);

    /// <summary>Gets the Teams every Person is on, for offering a Caregiver's Teams.</summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>For each Person on a Team, the Teams in the church's order.</returns>
    Task<IReadOnlyDictionary<int, IReadOnlyList<LogTeamChoice>>> GetTeamsByCaregiverAsync(ChurchConnectionsContext context, CancellationToken cancellationToken = default);
}

/// <summary>Builds the Log form's lists. See <see cref="IGetLogChoicesProcessor"/>.</summary>
public sealed class GetLogChoicesProcessor : IGetLogChoicesProcessor
{
    /// <inheritdoc />
    public async Task<LogChoices> GetAsync(
        ChurchConnectionsContext context, CurrentAccess caller, bool sensitiveInFull, int? alsoKindId, int? alsoReasonId, CancellationToken cancellationToken = default)
    {
        var kinds = await context.Kinds.IncludingDeleted()
            .Where(k => !k.IsDeleted || k.Id == alsoKindId)
            .OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new LogKindChoice(k.Id, k.Name, k.Picture, k.Color, k.OffersMood))
            .ToListAsync(cancellationToken);

        // A Sensitive Reason shows as its neutral label to someone without access; the identifier stays so the chip can still be pressed.
        var reasons = (await context.Reasons.IncludingDeleted()
                .Where(r => !r.IsDeleted || r.Id == alsoReasonId)
                .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
                .Select(r => new { r.Id, r.Name, r.IsSensitive })
                .ToListAsync(cancellationToken))
            .Select(r => r.IsSensitive && !sensitiveInFull
                ? new LogReasonChoice(r.Id, LabelledItem.NeutralLabel, true)
                : new LogReasonChoice(r.Id, r.Name, false))
            .ToList();

        var anchors = await context.MoodAnchors.OrderBy(a => a.Face).Select(a => a.Phrase).ToListAsync(cancellationToken);
        var notesEnabled = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.NotesEnabled).SingleAsync(cancellationToken);

        return new LogChoices(kinds, reasons, anchors, notesEnabled, caller.PersonId, await GetCaregiverGroupsAsync(context, caller, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, IReadOnlyList<LogTeamChoice>>> GetTeamsByCaregiverAsync(ChurchConnectionsContext context, CancellationToken cancellationToken = default)
    {
        var memberships = await context.TeamCaregivers
            .OrderBy(c => c.Team!.SortOrder).ThenBy(c => c.TeamId)
            .Select(c => new { c.PersonId, Team = new LogTeamChoice(c.TeamId, c.Team!.Name) })
            .ToListAsync(cancellationToken);
        return memberships.GroupBy(m => m.PersonId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<LogTeamChoice>)g.Select(m => m.Team).ToList());
    }

    private async Task<IReadOnlyList<LogCaregiverGroup>> GetCaregiverGroupsAsync(
        ChurchConnectionsContext context, CurrentAccess caller, CancellationToken cancellationToken)
    {
        var teamsByCaregiver = await GetTeamsByCaregiverAsync(context, cancellationToken);
        var teams = await context.Teams
            .Include(t => t.Caregivers.Where(c => !c.IsDeleted)).ThenInclude(c => c.Person)
            .AsSplitQuery()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);

        LogCaregiverChoice Choice(TeamCaregiver caregiver) => new(
            caregiver.PersonId,
            caregiver.Person!.FirstName + " " + caregiver.Person.LastName,
            caregiver.PersonId == caller.PersonId,
            teamsByCaregiver.GetValueOrDefault(caregiver.PersonId) ?? []);

        // An Admin may log for every Caregiver, a Coordinator for the Caregivers of the Teams they coordinate, and any
        // other Caregiver for themselves alone.
        var groups = new List<LogCaregiverGroup>();
        foreach (var team in teams)
        {
            var offered = caller.IsAdmin || caller.CoordinatedTeamIds.Contains(team.Id)
                ? team.Caregivers
                : team.Caregivers.Where(c => c.PersonId == caller.PersonId).ToList();
            if (offered.Count > 0)
            {
                groups.Add(new LogCaregiverGroup(team.Id, team.Name, offered.OrderBy(c => c.Position).ThenBy(c => c.Id).Select(Choice).ToList()));
            }
        }

        return groups;
    }
}
