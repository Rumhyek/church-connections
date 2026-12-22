using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Adds a custom Role. See <see cref="IAddRoleService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class AddRoleService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IAddRoleService
{
    /// <inheritdoc />
    public async Task<AddRoleResult> AddAsync(string name, IReadOnlyCollection<Permission> permissions, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return new AddRoleResult(AddRoleOutcome.NameEmpty);
        }

        var wanted = permissions.Distinct().ToList();
        if (wanted.Contains(Permission.ChangeSettings) || wanted.Any(p => !RoleDefinitions.Grantable.Contains(p)))
        {
            return new AddRoleResult(AddRoleOutcome.PermissionNotGrantable);
        }

        if (wanted.Count == 0)
        {
            return new AddRoleResult(AddRoleOutcome.NoPermissions);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var lower = trimmed.ToLowerInvariant();
        if (await context.Roles.AnyAsync(r => r.Name.ToLower() == lower, cancellationToken))
        {
            return new AddRoleResult(AddRoleOutcome.NameInUse);
        }

        // A custom Role starts with no row in any field's list of Roles that see it: it sees no optional field until Privacy says so.
        var role = new Role
        {
            Name = trimmed,
            Permissions = wanted.OrderBy(p => (int)p).Select(p => new RolePermission { Permission = p }).ToList(),
        };
        context.Roles.Add(role);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another Admin added the same name at the same moment: the unique index on the name decides.
            return new AddRoleResult(AddRoleOutcome.NameInUse);
        }

        return new AddRoleResult(AddRoleOutcome.Added, role.Id);
    }
}
