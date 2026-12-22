using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Gets the church's Timeline length for anyone signed in. See <see cref="IGetTimelineLengthService"/>. The value lives on
/// the church row (<see cref="Church.TimelineMonths"/>), which every Service that draws a Timeline reads through this one.
/// </summary>
/// <param name="access">Says who is signed in.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetTimelineLengthService(IGetCurrentAccessProcessor access, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetTimelineLengthService
{
    /// <inheritdoc />
    public async Task<int> GetAsync(CancellationToken cancellationToken = default)
    {
        if (await access.GetAsync(cancellationToken) is null)
        {
            throw new NotPermittedException();
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.TimelineMonths).SingleAsync(cancellationToken);
    }
}
