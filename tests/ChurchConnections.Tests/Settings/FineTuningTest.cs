using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Settings;

/// <summary>The base for tests of the Fine tuning Services: the Admin's three Services over a real database, with invented data.</summary>
public abstract class FineTuningTest : RulesTest
{
    /// <summary>The day the test clock says it is.</summary>
    protected static readonly DateOnly Today = new(2026, 12, 20);

    /// <summary>Reads the six entries as the Admin.</summary>
    protected async Task<IReadOnlyList<FineTuningEntry>> EntriesAsync(TestChurch church) => await AdminService<IGetFineTuningService>(church).GetAsync();

    /// <summary>Reads one entry as the Admin.</summary>
    protected async Task<FineTuningEntry> EntryAsync(TestChurch church, string key) => (await EntriesAsync(church)).Single(e => e.Key == key);

    /// <summary>Saves one entry as the Admin.</summary>
    protected Task<SaveFineTuningResult> SaveAsync(TestChurch church, string key, params int[] numbers) =>
        AdminService<ISaveFineTuningService>(church).SaveAsync(key, numbers);

    /// <summary>Previews one entry as the Admin.</summary>
    protected Task<FineTuningPreview> PreviewAsync(TestChurch church, string key, params int[] numbers) =>
        AdminService<IPreviewFineTuningChangeService>(church).PreviewAsync(key, numbers);

    /// <summary>Gives a Person a temporary Circumstance whose review date is a number of days from today.</summary>
    protected async Task AddReviewCircumstanceAsync(TestChurch church, int personId, string typeName, int reviewInDays)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        context.Circumstances.Add(new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = Today.AddDays(-40), ReviewDate = Today.AddDays(reviewInDays) });
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Makes every Rule take effect a year ago, so a Connection dated within the last months counts toward it. A Rule's
    /// Interval is counted from the day it took effect, and a new church's Rules took effect today.
    /// </summary>
    protected async Task BackdateRulesAsync(TestChurch church)
    {
        await using var context = church.Context();
        foreach (var rule in await context.Rules.ToListAsync())
        {
            rule.TookEffectOn = Today.AddYears(-1);
        }

        await context.SaveChangesAsync();
    }
}
