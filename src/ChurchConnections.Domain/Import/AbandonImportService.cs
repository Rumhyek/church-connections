using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Import;

/// <summary>Discards a held file. See <see cref="IAbandonImportService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="current">The signed-in church.</param>
/// <param name="held">Where uploaded files wait.</param>
public sealed class AbandonImportService(
    IAuthorizeActionProcessor authorize,
    IGetCurrentChurchAndLoginProcessor current,
    IHoldPendingImportProcessor held) : IAbandonImportService
{
    /// <inheritdoc />
    public async Task AbandonAsync(string pendingImportId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        if (current.Get().ChurchId is { } churchId)
        {
            held.Release(churchId, pendingImportId);
        }
    }
}
