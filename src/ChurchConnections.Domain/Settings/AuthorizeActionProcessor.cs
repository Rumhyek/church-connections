using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Answers the authorization questions of ADR 0010. See <see cref="IAuthorizeActionProcessor"/>.</summary>
/// <param name="access">Reads the current Login's Role, Person and Teams.</param>
/// <param name="contexts">Makes the context used to ask whether a Caregiver is on a Team.</param>
public sealed class AuthorizeActionProcessor(
    IGetCurrentAccessProcessor access,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IAuthorizeActionProcessor
{
    /// <inheritdoc />
    public async Task<bool> MayAsync(Permission permission, CancellationToken cancellationToken = default) =>
        await access.GetAsync(cancellationToken) is { } now && now.Permissions.Contains(permission);

    /// <inheritdoc />
    public async Task<bool> MayChangeSettingsAsync(CancellationToken cancellationToken = default) =>
        await access.GetAsync(cancellationToken) is { IsAdmin: true };

    /// <inheritdoc />
    public async Task<bool> MayActForTeamAsync(int teamId, CancellationToken cancellationToken = default) =>
        await access.GetAsync(cancellationToken) is { } now && (now.IsAdmin || now.CoordinatedTeamIds.Contains(teamId));

    /// <inheritdoc />
    public async Task<bool> MayLogConnectionAsync(int caregiverId, int teamId, CancellationToken cancellationToken = default)
    {
        if (await access.GetAsync(cancellationToken) is not { } now)
        {
            return false;
        }

        if (now.IsAdmin)
        {
            return true;
        }

        // A Login linked to a Caregiver logs its own, whatever its Role. A Person who is on no Team is no Caregiver.
        if (now.PersonId == caregiverId && now.CaregiverTeamIds.Count > 0)
        {
            return true;
        }

        if (!now.CoordinatedTeamIds.Contains(teamId))
        {
            return false;
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.TeamCaregivers.AnyAsync(c => c.TeamId == teamId && c.PersonId == caregiverId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> MayCorrectConnectionAsync(int caregiverId, int teamId, CancellationToken cancellationToken = default) =>
        await access.GetAsync(cancellationToken) is { } now
        && (now.IsAdmin || now.PersonId == caregiverId || now.CoordinatedTeamIds.Contains(teamId));

    /// <inheritdoc />
    public async Task<bool> MayChangeCircumstanceOrPreferenceAsync(CancellationToken cancellationToken = default) =>
        await access.GetAsync(cancellationToken) is { } now && (now.IsAdmin || now.CoordinatedTeamIds.Count > 0);
}
