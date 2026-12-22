using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Gets the Persons a Caregiver may be chosen from. See <see cref="IGetTeamCaregiverCandidatesService"/>. A Caregiver need not
/// be an adult: the directory holds no age, so the only condition is an active Membership status.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTeamCaregiverCandidatesService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetTeamCaregiverCandidatesService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<TeamPerson>> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var persons = await context.Persons.AsNoTracking()
            .Where(p => p.MembershipStatus!.CountsAsActive)
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);
        return persons.Select(TeamPersonNames.Of).ToList();
    }
}
