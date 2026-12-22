using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ChurchConnections.Domain.Settings;

/// <summary>What the Services that remove or demote a Login share: the last-Admin rule.</summary>
internal static class LoginAdministration
{
    /// <summary>
    /// Starts the transaction in which a Login is removed or demoted, and takes the church's Admin lock in it. Two Admins
    /// who demote or remove each other at the same moment wait their turn here, so the second one sees what the first
    /// did and the church is never left without an Admin. The lock is released when the transaction ends.
    /// </summary>
    /// <param name="context">The context of the operation.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The transaction. Commit it after the change is saved.</returns>
    public static async Task<IDbContextTransaction> BeginGuardedChangeAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // The first number says which kind of lock it is, so it cannot collide with any other advisory lock; the second is the church.
        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({AdminLockKind}, {context.CurrentChurchId!.Value})", cancellationToken);
        return transaction;
    }

    private const int AdminLockKind = 1805;

    /// <summary>
    /// Whether another Login that is not removed holds the built-in Admin Role, an unused invitation included. A church
    /// that would be left with none is locked out of Settings, so the Services that remove or demote an Admin ask this first.
    /// </summary>
    public static Task<bool> AnotherAdminExistsAsync(ChurchConnectionsContext context, int loginId, CancellationToken cancellationToken) =>
        context.Logins.AnyAsync(
            l => l.Id != loginId && !l.IsDeleted && l.Role!.BuiltIn == BuiltInRole.Admin, cancellationToken);

    /// <summary>Whether the Login holds the built-in Admin Role.</summary>
    public static Task<bool> IsAdminAsync(ChurchConnectionsContext context, int loginId, CancellationToken cancellationToken) =>
        context.Logins.AnyAsync(l => l.Id == loginId && l.Role!.BuiltIn == BuiltInRole.Admin, cancellationToken);
}
