using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Loads the settings and builds the scope. See <see cref="IGetFieldAccessProcessor"/>.</summary>
/// <param name="access">Reads the current Login.</param>
/// <param name="contexts">Makes the context.</param>
/// <param name="onTeams">Says which Persons are on the Teams the Login coordinates.</param>
public sealed class GetFieldAccessProcessor(
    IGetCurrentAccessProcessor access,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetPersonIdsOnTeamsProcessor onTeams) : IGetFieldAccessProcessor
{
    /// <inheritdoc />
    public async Task<FieldAccessScope> GetAsync(FieldContext context, CancellationToken cancellationToken = default)
    {
        var now = await access.RequireAsync(cancellationToken);

        await using var database = await contexts.CreateDbContextAsync(cancellationToken);
        var notesEnabled = await database.Churches
            .Where(c => c.Id == now.ChurchId)
            .Select(c => c.NotesEnabled)
            .SingleAsync(cancellationToken);
        var rows = await database.FieldPrivacies
            .Select(p => new
            {
                p.BuiltInField,
                p.CustomFieldDefinitionId,
                p.TeamCoordinatorSees,
                p.MayPrint,
                RoleIds = p.Roles.Select(r => r.RoleId).ToList(),
            })
            .ToListAsync(cancellationToken);

        FieldRule RuleOf(IEnumerable<int> roleIds, bool coordinatorSees, bool mayPrint) => new(roleIds.ToHashSet(), coordinatorSees, mayPrint);

        var settings = new FieldPrivacySettings(
            notesEnabled,
            rows.Where(r => r.BuiltInField is not null)
                .ToDictionary(r => r.BuiltInField!.Value, r => RuleOf(r.RoleIds, r.TeamCoordinatorSees, r.MayPrint)),
            rows.Where(r => r.CustomFieldDefinitionId is not null)
                .ToDictionary(r => r.CustomFieldDefinitionId!.Value, r => RuleOf(r.RoleIds, r.TeamCoordinatorSees, r.MayPrint)));

        var persons = now.CoordinatedTeamIds.Count == 0
            ? new HashSet<int>()
            : await onTeams.GetAsync(now.CoordinatedTeamIds, cancellationToken);

        return new FieldAccessScope(settings, now.RoleId, now.IsAdmin, persons, context);
    }
}
