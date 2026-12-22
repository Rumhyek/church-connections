using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>What the Services that remove or demote a Login share: the last-Admin rule.</summary>
internal static class LoginAdministration
{
    /// <summary>
    /// Whether another Login that is not removed holds the built-in Admin Role. A church that would be left with none is
    /// locked out of Settings, so the Services that remove or demote an Admin ask this first.
    /// </summary>
    public static Task<bool> AnotherAdminExistsAsync(ChurchConnectionsContext context, int loginId, CancellationToken cancellationToken) =>
        context.Logins.AnyAsync(
            l => l.Id != loginId && !l.IsDeleted && l.Role!.BuiltIn == BuiltInRole.Admin, cancellationToken);

    /// <summary>Whether the Login holds the built-in Admin Role.</summary>
    public static Task<bool> IsAdminAsync(ChurchConnectionsContext context, int loginId, CancellationToken cancellationToken) =>
        context.Logins.AnyAsync(l => l.Id == loginId && l.Role!.BuiltIn == BuiltInRole.Admin, cancellationToken);
}
