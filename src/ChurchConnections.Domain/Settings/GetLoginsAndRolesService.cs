using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Reads the Logins and Roles section. See <see cref="IGetLoginsAndRolesService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class GetLoginsAndRolesService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize) : IGetLoginsAndRolesService
{
    /// <inheritdoc />
    public async Task<LoginsAndRoles> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var logins = await context.Logins
            .OrderBy(l => l.Email)
            .Select(l => new
            {
                l.Id,
                l.PersonId,
                PersonFirstName = l.Person == null ? null : l.Person.FirstName,
                PersonLastName = l.Person == null ? null : l.Person.LastName,
                l.Email,
                l.RoleId,
                RoleName = l.Role!.Name,
                IsAdmin = l.Role.BuiltIn == BuiltInRole.Admin,
                l.LastSignedInAt,
            })
            .ToListAsync(cancellationToken);

        var roles = await context.Roles
            .OrderBy(r => r.BuiltIn == null ? 1 : 0).ThenBy(r => r.BuiltIn).ThenBy(r => r.Name)
            .Select(r => new { r.Id, r.Name, r.BuiltIn, Permissions = r.Permissions.Select(p => p.Permission).ToList() })
            .ToListAsync(cancellationToken);

        // An unused invitation counts as an Admin, as in the prototype: the Admin Role is held from the moment of the invitation.
        var admins = logins.Count(l => l.IsAdmin);
        var loginRows = logins.Select(l => new LoginRow(
            l.Id,
            l.PersonId,
            l.PersonFirstName is null ? null : $"{l.PersonFirstName} {l.PersonLastName}",
            l.Email ?? string.Empty,
            l.RoleId,
            l.RoleName,
            l.LastSignedInAt is { } at ? DateOnly.FromDateTime(at.UtcDateTime) : null,
            l.LastSignedInAt is null,
            l.IsAdmin && admins == 1)).ToList();

        var roleRows = roles.Select(r =>
        {
            var permissions = r.Permissions.OrderBy(p => (int)p).ToList();
            return new RoleRow(r.Id, r.Name, r.BuiltIn is null, permissions, RoleDefinitions.Sentence(permissions), logins.Count(l => l.RoleId == r.Id));
        }).ToList();

        return new LoginsAndRoles(loginRows, roleRows, RoleDefinitions.Grantable);
    }
}
