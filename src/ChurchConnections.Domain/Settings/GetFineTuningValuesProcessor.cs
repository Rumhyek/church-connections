using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Reads the current church's Fine tuning values. See <see cref="IGetFineTuningValuesProcessor"/>.</summary>
/// <param name="contexts">Makes the context.</param>
public sealed class GetFineTuningValuesProcessor(IDbContextFactory<ChurchConnectionsContext> contexts) : IGetFineTuningValuesProcessor
{
    /// <inheritdoc />
    public async Task<FineTuningValues> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        return await context.Churches.AsNoTracking()
            .Where(c => c.Id == context.CurrentChurchId)
            .Select(c => c.FineTuning)
            .SingleAsync(cancellationToken);
    }
}
