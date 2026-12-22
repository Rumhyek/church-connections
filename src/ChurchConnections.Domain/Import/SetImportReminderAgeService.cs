using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Sets the Import reminder age. See <see cref="ISetImportReminderAgeService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="contexts">Opens a context for the current church.</param>
public sealed class SetImportReminderAgeService(
    IAuthorizeActionProcessor authorize,
    IDbContextFactory<ChurchConnectionsContext> contexts) : ISetImportReminderAgeService
{
    /// <inheritdoc />
    public async Task SetAsync(int days, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        if (days is < ISetImportReminderAgeService.MinimumDays or > ISetImportReminderAgeService.MaximumDays)
        {
            throw new ArgumentOutOfRangeException(
                nameof(days), days, $"The reminder age is from {ISetImportReminderAgeService.MinimumDays} to {ISetImportReminderAgeService.MaximumDays} days.");
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var church = await context.Churches.SingleAsync(c => c.Id == context.CurrentChurchId, cancellationToken);
        church.ImportReminderDays = days;
        await context.SaveChangesAsync(cancellationToken);
    }
}
