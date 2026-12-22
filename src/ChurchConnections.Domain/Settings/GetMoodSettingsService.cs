using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets the Mood section. See <see cref="IGetMoodSettingsService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class GetMoodSettingsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : IGetMoodSettingsService
{
    /// <inheritdoc />
    public async Task<MoodSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var anchors = await context.MoodAnchors.AsNoTracking().OrderBy(a => a.Face).Select(a => a.Phrase).ToListAsync(cancellationToken);
        var kinds = await context.Kinds.AsNoTracking().OrderBy(k => k.SortOrder).ThenBy(k => k.Id)
            .Select(k => new MoodKindChoice(k.Id, k.Name, k.Picture, k.Color, k.OffersMood))
            .ToListAsync(cancellationToken);
        return new MoodSettings(anchors, kinds);
    }
}
