using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>Gets where the Import section stands. See <see cref="IGetImportOverviewService"/>.</summary>
/// <param name="authorize">Asks whether the caller is an Admin.</param>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="time">The clock, for the age of the last Import.</param>
public sealed class GetImportOverviewService(
    IAuthorizeActionProcessor authorize,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    TimeProvider time) : IGetImportOverviewService
{
    /// <inheritdoc />
    public async Task<ImportOverview> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var reminderDays = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.ImportReminderDays).SingleAsync(cancellationToken);
        var sourceName = await context.SourceSystems.OrderBy(s => s.Id).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) ?? "the Source system";
        var runs = await context.ImportRuns.AsNoTracking().OrderByDescending(r => r.RanAt).ThenByDescending(r => r.Id).ToListAsync(cancellationToken);

        var past = runs.Select(r => new PastImport(r.Id, DateOnly.FromDateTime(r.RanAt.UtcDateTime), r.FileName, r.NewCount, r.ChangedCount, r.NoLongerPresentCount)).ToList();
        var age = ImportAge.Of(past.FirstOrDefault()?.On, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), reminderDays);
        return new ImportOverview(sourceName, past.FirstOrDefault()?.On, age.Days, reminderDays, age.IsPastReminder, age.DaysUntilReminder, past);
    }
}
