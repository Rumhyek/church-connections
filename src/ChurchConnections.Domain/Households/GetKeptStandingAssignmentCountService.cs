using ChurchConnections.Abstractions.Households;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Households;

/// <summary>
/// Counts the Standing assignments a Team holds, whatever its type. Changing a Team's type writes nothing to Standing
/// assignments, so this is the number kept while the Team is a Committee and the number restored when it is Standing
/// again. See <see cref="IGetKeptStandingAssignmentCountService"/>.
/// </summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetKeptStandingAssignmentCountService(
    IAuthorizeActionProcessor authorize,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IGetKeptStandingAssignmentCountService
{
    /// <inheritdoc />
    public async Task<int> GetAsync(int teamId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.StandingAssignments.CountAsync(s => s.TeamId == teamId, cancellationToken);
    }
}
