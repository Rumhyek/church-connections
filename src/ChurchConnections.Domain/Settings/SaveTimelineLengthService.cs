using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Sets the church's Timeline length. See <see cref="ISaveTimelineLengthService"/>. The database holds the same four values in a check constraint.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveTimelineLengthService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveTimelineLengthService
{
    /// <inheritdoc />
    public async Task<SaveSettingsResult> SaveAsync(int months, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        if (!TimelineLengthChoices.Months.Contains(months))
        {
            return new SaveSettingsResult(["Choose 6, 12, 18 or 24 months."]);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var church = await context.Churches.SingleAsync(c => c.Id == context.CurrentChurchId, cancellationToken);
        church.TimelineMonths = months;
        await context.SaveChangesAsync(cancellationToken);
        return new SaveSettingsResult([]);
    }
}
