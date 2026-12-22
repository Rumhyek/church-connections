using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Removes a custom Role. See <see cref="IRemoveRoleService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class RemoveRoleService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IRemoveRoleService
{
    /// <inheritdoc />
    public async Task<RemoveRoleOutcome> RemoveAsync(int roleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        // The same lock as an invitation and a Role change take: a Role is removed only when no Login holds it, and a Login
        // is given a Role only while it is not removed, so the two cannot interleave.
        await using var transaction = await LoginAdministration.BeginGuardedChangeAsync(context, cancellationToken);
        var role = await context.Roles.SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (role is null)
        {
            return RemoveRoleOutcome.NotFound;
        }

        if (role.BuiltIn is not null)
        {
            return RemoveRoleOutcome.BuiltIn;
        }

        if (await context.Logins.AnyAsync(l => l.RoleId == roleId, cancellationToken))
        {
            return RemoveRoleOutcome.InUse;
        }

        // The Role is set aside, and the fields it could see in Privacy go with it so Privacy shows no column for it.
        role.IsDeleted = true;
        context.FieldPrivacyRoles.RemoveRange(context.FieldPrivacyRoles.Where(r => r.RoleId == roleId));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RemoveRoleOutcome.Removed;
    }
}
