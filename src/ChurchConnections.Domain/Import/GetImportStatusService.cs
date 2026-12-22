using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Gets the Import's age and flag count for an Admin. See <see cref="IGetImportStatusService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="time">The clock.</param>
public sealed class GetImportStatusService(
    IAuthorizeActionProcessor authorize,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    TimeProvider time) : IGetImportStatusService
{
    /// <inheritdoc />
    public async Task<ImportStatus?> GetAsync(CancellationToken cancellationToken = default)
    {
        // Import is the Admin's job: anyone else, even a Coordinator, gets nothing and not an error, so Home can ask without a guard.
        if (!await authorize.MayChangeSettingsAsync(cancellationToken))
        {
            return null;
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var reminderDays = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.ImportReminderDays).SingleAsync(cancellationToken);
        var last = await context.ImportRuns.AsNoTracking().OrderByDescending(r => r.RanAt).ThenByDescending(r => r.Id)
            .Select(r => new { r.Id, r.RanAt }).FirstOrDefaultAsync(cancellationToken);
        var age = ImportAge.Of(last is null ? null : DateOnly.FromDateTime(last.RanAt.UtcDateTime), DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), reminderDays);

        var flagged = last is null
            ? 0
            : await context.ImportFlags.AsNoTracking()
                .CountAsync(f => f.ImportRunId == last.Id && f.ClearedAt == null && context.Persons.Any(p => p.Id == f.PersonId), cancellationToken);
        return new ImportStatus(age.Days, reminderDays, age.IsPastReminder, flagged);
    }
}
