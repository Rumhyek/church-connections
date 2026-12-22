using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Reads the current Login's access. See <see cref="IGetCurrentAccessProcessor"/>.</summary>
/// <param name="contexts">Makes the context; the church filter keeps the lookup to the current church.</param>
/// <param name="current">Says which Login is calling.</param>
public sealed class GetCurrentAccessProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IGetCurrentChurchAndLoginProcessor current) : IGetCurrentAccessProcessor
{
    /// <inheritdoc />
    public async Task<CurrentAccess?> GetAsync(CancellationToken cancellationToken = default)
    {
        var who = current.Get();
        if (who.ChurchId is not { } churchId || who.LoginId is not { } loginId)
        {
            return null;
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var login = await context.Logins
            .Where(l => l.Id == loginId)
            .Select(l => new { l.Email, l.RoleId, l.PersonId })
            .SingleOrDefaultAsync(cancellationToken);
        if (login is null)
        {
            return null;
        }

        var role = await context.Roles
            .IncludingDeleted()
            .Where(r => r.Id == login.RoleId)
            .Select(r => new { r.Name, r.BuiltIn, Permissions = r.Permissions.Select(p => p.Permission).ToList() })
            .SingleAsync(cancellationToken);

        var displayName = login.Email ?? string.Empty;
        HashSet<int> caregiverTeams = [];
        HashSet<int> coordinatedTeams = [];
        if (login.PersonId is { } personId)
        {
            var person = await context.Persons
                .Where(p => p.Id == personId)
                .Select(p => p.FirstName + " " + p.LastName)
                .SingleOrDefaultAsync(cancellationToken);
            displayName = person ?? displayName;

            caregiverTeams = (await context.Teams
                .Where(t => t.Caregivers.Any(c => c.PersonId == personId))
                .Select(t => t.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
            coordinatedTeams = (await context.Teams
                .Where(t => t.CoordinatorId == personId)
                .Select(t => t.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
        }

        return new CurrentAccess(
            churchId, loginId, login.Email ?? string.Empty, displayName, login.RoleId, role.Name, role.BuiltIn,
            role.Permissions.ToHashSet(), login.PersonId, caregiverTeams, coordinatedTeams);
    }

    /// <inheritdoc />
    public async Task<CurrentAccess> RequireAsync(CancellationToken cancellationToken = default) =>
        await GetAsync(cancellationToken) ?? throw new NotPermittedException("There is no current Login.");
}
