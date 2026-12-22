using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>
/// The line for the Import section: how long ago the last Import was, and, as a warning with the words and not only a mark,
/// that it is past the reminder ("Last one 79 days ago, past the 60-day reminder").
/// </summary>
/// <param name="contexts">Opens a context for the current church.</param>
/// <param name="time">The clock.</param>
public sealed class GetImportSectionSummaryProcessor(IDbContextFactory<ChurchConnectionsContext> contexts, TimeProvider time) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Import;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var reminderDays = await context.Churches.Where(c => c.Id == context.CurrentChurchId).Select(c => c.ImportReminderDays).SingleAsync(cancellationToken);
        var last = await context.ImportRuns.AsNoTracking().OrderByDescending(r => r.RanAt).Select(r => (DateTimeOffset?)r.RanAt).FirstOrDefaultAsync(cancellationToken);
        var age = ImportAge.Of(last is { } ranAt ? DateOnly.FromDateTime(ranAt.UtcDateTime) : null, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), reminderDays);

        return age.Days is not { } days
            ? new SettingsSectionSummary(Section, "No Import yet", true)
            : age.IsPastReminder
                ? new SettingsSectionSummary(Section, $"Last one {Ago(days)}, past the {reminderDays}-day reminder", true)
                : new SettingsSectionSummary(Section, $"Last one {Ago(days)}", false);
    }

    private static string Ago(int days) => days switch { 0 => "today", 1 => "1 day ago", _ => $"{days} days ago" };
}
