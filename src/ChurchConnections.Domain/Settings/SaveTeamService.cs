using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Validates and saves a new or changed Team. See <see cref="ISaveTeamService"/>. The one place a Coordinator is set
/// (ADR 0010). Changing the type changes that value and nothing else, so Standing assignments stay in place.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveTeamService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveTeamService
{
    /// <inheritdoc />
    public async Task<SaveTeamResult> SaveAsync(TeamDraft draft, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        Team? team = null;
        if (draft.Id is { } id)
        {
            team = await context.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
            if (team is null)
            {
                return Refused("That Team is no longer there.");
            }
        }

        var problems = new List<string>();
        var name = (draft.Name ?? "").Trim();
        if (name.Length == 0)
        {
            problems.Add("Give the Team a name.");
        }
        else if (await context.Teams.AnyAsync(t => t.Id != draft.Id && t.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            problems.Add($"There is already a Team called \u201c{name}\u201d.");
        }

        if (!Enum.IsDefined(draft.Type))
        {
            problems.Add("Choose Committee or Standing.");
        }

        var caregiverIds = (draft.CaregiverIds ?? []).Distinct().ToList();
        var known = await context.Persons.Where(p => caregiverIds.Contains(p.Id)).Select(p => p.Id).ToListAsync(cancellationToken);
        if (known.Count != caregiverIds.Count)
        {
            problems.Add("Choose Caregivers from the people in the directory.");
        }

        // A Team with no Coordinator takes its first Caregiver as Coordinator, so it is not left without one.
        var coordinatorId = draft.CoordinatorId;
        if (coordinatorId is null && caregiverIds.Count > 0 && team?.CoordinatorId is null)
        {
            coordinatorId = caregiverIds[0];
        }

        if (caregiverIds.Count == 0)
        {
            if (team?.CoordinatorId is not null || coordinatorId is not null)
            {
                problems.Add("The Coordinator cannot be removed while Coordinator. Choose another Caregiver first.");
            }
        }
        else if (coordinatorId is null)
        {
            problems.Add("Choose one of the Caregivers as Coordinator.");
        }
        else if (!caregiverIds.Contains(coordinatorId.Value))
        {
            problems.Add(team?.CoordinatorId == coordinatorId
                ? "The Coordinator cannot be removed while Coordinator. To change the Coordinator, choose another Caregiver first."
                : "The Coordinator must be one of the Team's Caregivers.");
        }

        if (problems.Count > 0)
        {
            return new SaveTeamResult(null, problems);
        }

        if (team is null)
        {
            var last = await context.Teams.Select(t => (int?)t.SortOrder).MaxAsync(cancellationToken);
            team = new Team { Name = name, Type = draft.Type, SortOrder = (last ?? 0) + 1 };
            context.Teams.Add(team);
        }
        else
        {
            team.Name = name;
            team.Type = draft.Type;
        }

        // A removed Caregiver's row stays, set aside, so the Connections and Standing assignments that point at it still
        // read; adding the same Person again brings the row back, because a Person is on a Team once.
        var rows = team.Id == 0
            ? []
            : await context.TeamCaregivers.IncludingDeleted().Where(c => c.TeamId == team.Id).ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            var index = caregiverIds.IndexOf(row.PersonId);
            row.IsDeleted = index < 0;
            if (index >= 0)
            {
                row.Position = index + 1;
            }
        }

        for (var index = 0; index < caregiverIds.Count; index++)
        {
            if (rows.All(r => r.PersonId != caregiverIds[index]))
            {
                team.Caregivers.Add(new TeamCaregiver { PersonId = caregiverIds[index], Position = index + 1 });
            }
        }

        team.CoordinatorId = coordinatorId;
        await context.SaveChangesAsync(cancellationToken);
        return new SaveTeamResult(team.Id, []);
    }

    private static SaveTeamResult Refused(string problem) => new(null, [problem]);
}
