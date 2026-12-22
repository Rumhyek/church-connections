using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Saves the Privacy section. See <see cref="ISavePrivacySettingsService"/>. It records the settings only: they are enforced
/// where data is read (<see cref="FieldAccess"/>). The Admin Role is put back on every field whatever the draft says, and a
/// field's Team Coordinator flag is stored on its row and is not a Role.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SavePrivacySettingsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISavePrivacySettingsService
{
    /// <inheritdoc />
    public async Task<SaveSettingsResult> SaveAsync(PrivacySettingsDraft draft, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var roles = await context.Roles.ToListAsync(cancellationToken);
        var adminId = roles.Single(r => r.BuiltIn == BuiltInRole.Admin).Id;
        var definitions = await context.CustomFieldDefinitions.Select(d => d.Id).ToListAsync(cancellationToken);

        var problems = new List<string>();
        if ((draft.Fields ?? []).GroupBy(f => (f.BuiltIn, f.CustomFieldDefinitionId)).Any(g => g.Count() > 1))
        {
            problems.Add("A field is in the table more than once.");
        }

        foreach (var field in draft.Fields ?? [])
        {
            if ((field.BuiltIn is null) == (field.CustomFieldDefinitionId is null))
            {
                problems.Add("Each row must be one field.");
            }
            else if (field.BuiltIn is { } builtIn && !Enum.IsDefined(builtIn))
            {
                problems.Add("A field in the table is not one the application knows.");
            }
            else if (field.CustomFieldDefinitionId is { } id && !definitions.Contains(id))
            {
                problems.Add("A Custom field in the table is no longer there.");
            }

            if ((field.RoleIds ?? []).Any(id => roles.All(r => r.Id != id)))
            {
                problems.Add("A Role in the table is no longer there.");
            }
        }

        if (problems.Count > 0)
        {
            return new SaveSettingsResult(problems.Distinct().ToList());
        }

        var church = await context.Churches.SingleAsync(c => c.Id == context.CurrentChurchId, cancellationToken);
        church.NotesEnabled = draft.NotesEnabled;

        var rows = await context.FieldPrivacies.Include(p => p.Roles).ToListAsync(cancellationToken);
        foreach (var field in draft.Fields ?? [])
        {
            var row = rows.SingleOrDefault(r => field.BuiltIn is { } b ? r.BuiltInField == b : r.CustomFieldDefinitionId == field.CustomFieldDefinitionId);
            if (row is null)
            {
                row = new FieldPrivacy { BuiltInField = field.BuiltIn, CustomFieldDefinitionId = field.CustomFieldDefinitionId };
                context.FieldPrivacies.Add(row);
            }

            row.MayPrint = field.MayPrint;
            row.TeamCoordinatorSees = field.TeamCoordinatorSees;

            var wanted = (field.RoleIds ?? []).Append(adminId).ToHashSet();
            foreach (var gone in row.Roles.Where(r => !wanted.Contains(r.RoleId)).ToList())
            {
                row.Roles.Remove(gone);
                context.FieldPrivacyRoles.Remove(gone);
            }

            foreach (var roleId in wanted.Where(id => row.Roles.All(r => r.RoleId != id)))
            {
                row.Roles.Add(new FieldPrivacyRole { RoleId = roleId });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return new SaveSettingsResult([]);
    }
}
