using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Removes a Login. See <see cref="IRemoveLoginService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class RemoveLoginService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IRemoveLoginService
{
    /// <inheritdoc />
    public async Task<RemoveLoginOutcome> RemoveAsync(int loginId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await LoginAdministration.BeginGuardedChangeAsync(context, cancellationToken);
        var login = await context.Logins.SingleOrDefaultAsync(l => l.Id == loginId, cancellationToken);
        if (login is null)
        {
            return RemoveLoginOutcome.NotFound;
        }

        if (await LoginAdministration.IsAdminAsync(context, loginId, cancellationToken)
            && !await LoginAdministration.AnotherAdminExistsAsync(context, loginId, cancellationToken))
        {
            return RemoveLoginOutcome.LastAdmin;
        }

        // Only the Login is set aside. The Person, their Connections and their place on a Team stay as they were. A new
        // security stamp ends every session on every device at its next validation.
        login.IsDeleted = true;
        login.SecurityStamp = Guid.NewGuid().ToString();
        context.UserTokens.RemoveRange(context.UserTokens.Where(t => t.UserId == loginId));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RemoveLoginOutcome.Removed;
    }
}
