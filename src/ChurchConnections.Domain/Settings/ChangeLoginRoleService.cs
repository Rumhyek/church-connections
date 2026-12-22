using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Changes a Login's Role. See <see cref="IChangeLoginRoleService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class ChangeLoginRoleService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IChangeLoginRoleService
{
    /// <inheritdoc />
    public async Task<ChangeLoginRoleOutcome> ChangeAsync(int loginId, int roleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await LoginAdministration.BeginGuardedChangeAsync(context, cancellationToken);
        var login = await context.Logins.SingleOrDefaultAsync(l => l.Id == loginId, cancellationToken);
        var newRole = await context.Roles.SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (login is null || newRole is null)
        {
            return ChangeLoginRoleOutcome.NotFound;
        }

        if (newRole.BuiltIn != BuiltInRole.Admin
            && await LoginAdministration.IsAdminAsync(context, loginId, cancellationToken)
            && !await LoginAdministration.AnotherAdminExistsAsync(context, loginId, cancellationToken))
        {
            return ChangeLoginRoleOutcome.LastAdmin;
        }

        // The Role is read afresh at each call, so the change applies at the Login's next call and the Login stays signed in.
        login.RoleId = newRole.Id;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ChangeLoginRoleOutcome.Changed;
    }
}
