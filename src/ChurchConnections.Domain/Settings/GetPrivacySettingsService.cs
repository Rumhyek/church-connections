using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Gets the Privacy section. See <see cref="IGetPrivacySettingsService"/>. The columns are the Roles that have not been
/// removed. The Team Coordinator column is a flag on each field and is not a Role, so it is never among them.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetPrivacySettingsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetPrivacySettingsService
{
    /// <summary>The built-in fields in the order the table lists them, with the name shown for each.</summary>
    internal static readonly IReadOnlyList<(BuiltInField Field, string Name)> BuiltInRows =
    [
        (BuiltInField.Note, "Notes"),
        (BuiltInField.Mood, "Mood"),
        (BuiltInField.Reason, "Reasons"),
        (BuiltInField.Circumstance, "Circumstances"),
        (BuiltInField.SensitiveItems, "Sensitive Reasons and Circumstances"),
    ];

    /// <inheritdoc />
    public async Task<PrivacySettings> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var notesEnabled = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.NotesEnabled).SingleAsync(cancellationToken);
        var roles = await context.Roles.AsNoTracking().ToListAsync(cancellationToken);
        var columns = roles
            .OrderBy(r => r.BuiltIn == BuiltInRole.Admin ? 0 : r.BuiltIn == BuiltInRole.Viewer ? 1 : 2)
            .ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(r => new PrivacyRole(r.Id, r.Name, r.BuiltIn == BuiltInRole.Admin))
            .ToList();
        var adminId = columns.Single(c => c.IsAdmin).Id;
        var visibleRoleIds = columns.Select(c => c.Id).ToHashSet();

        var rows = await context.FieldPrivacies.AsNoTracking().Include(p => p.Roles).ToListAsync(cancellationToken);
        var definitions = await context.CustomFieldDefinitions.AsNoTracking().OrderBy(d => d.Name).ThenBy(d => d.Id).ToListAsync(cancellationToken);

        PrivacyField Make(FieldPrivacy? row, BuiltInField? builtIn, int? definitionId, string name) => new(
            builtIn, definitionId, name,
            // The Admin is always in, whether or not the row says so, and a removed Role is never offered.
            [adminId, .. (row?.Roles ?? []).Select(r => r.RoleId).Where(id => id != adminId && visibleRoleIds.Contains(id)).Order()],
            row?.TeamCoordinatorSees ?? false,
            row?.MayPrint ?? false);

        var fields = BuiltInRows.Select(b => Make(rows.SingleOrDefault(r => r.BuiltInField == b.Field), b.Field, null, b.Name)).ToList();
        fields.AddRange(definitions.Select(d => Make(rows.SingleOrDefault(r => r.CustomFieldDefinitionId == d.Id), null, d.Id, d.Name)));
        return new PrivacySettings(notesEnabled, columns, fields);
    }
}
