using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Removes a Connection. See <see cref="IRemoveConnectionService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="access">Says who is calling.</param>
/// <param name="authorize">Asks whether the caller may remove the Connection.</param>
/// <param name="describe">Says whether a Need is open again.</param>
public sealed class RemoveConnectionService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentAccessProcessor access,
    IAuthorizeActionProcessor authorize,
    IDescribeSavedConnectionProcessor describe) : IRemoveConnectionService
{
    /// <inheritdoc />
    public async Task<RemovedConnection> RemoveAsync(int connectionId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var connection = await context.Connections.SingleOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new InvalidConnectionException("That Connection does not exist.");
        await authorize.RequireCorrectConnectionAsync(connection.CaregiverId, connection.TeamId, cancellationToken);

        // The row stays, hidden, so the mistake can be undone and the audit trail still points at it.
        connection.IsDeleted = true;
        await context.SaveChangesAsync(cancellationToken);

        // A Need has no state of its own: it is open again simply because no completed Connection now names it.
        var reopened = connection.NeedId is { } needId && connection.Outcome == Outcome.Completed && await describe.IsNeedOpenAsync(needId, cancellationToken)
            ? needId
            : (int?)null;
        return new RemovedConnection(reopened);
    }
}
