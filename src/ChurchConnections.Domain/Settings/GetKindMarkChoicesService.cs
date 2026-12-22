using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets the pictures and colors a new Kind's mark may use. See <see cref="IGetKindMarkChoicesService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
public sealed class GetKindMarkChoicesService(IAuthorizeActionProcessor authorize) : IGetKindMarkChoicesService
{
    /// <inheritdoc />
    public async Task<KindMarkChoices> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        return new KindMarkChoices(Enum.GetValues<KindPicture>(), Enum.GetValues<KindColor>());
    }
}
