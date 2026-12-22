using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Links a Login to a Person. See <see cref="ILinkLoginToPersonService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class LinkLoginToPersonService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : ILinkLoginToPersonService
{
    /// <inheritdoc />
    public async Task<LinkLoginToPersonOutcome> LinkAsync(int loginId, int? personId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var login = await context.Logins.SingleOrDefaultAsync(l => l.Id == loginId, cancellationToken);
        if (login is null)
        {
            return LinkLoginToPersonOutcome.NotFound;
        }

        if (personId is not { } id)
        {
            login.PersonId = null;
            await context.SaveChangesAsync(cancellationToken);
            return LinkLoginToPersonOutcome.Cleared;
        }

        if (!await context.Persons.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return LinkLoginToPersonOutcome.NotFound;
        }

        if (await context.Logins.AnyAsync(l => l.PersonId == id && l.Id != loginId, cancellationToken))
        {
            return LinkLoginToPersonOutcome.PersonAlreadyLinked;
        }

        login.PersonId = id;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another Admin linked the same Person between the check and the save: the unique index on the link decides.
            return LinkLoginToPersonOutcome.PersonAlreadyLinked;
        }

        return LinkLoginToPersonOutcome.Linked;
    }
}
