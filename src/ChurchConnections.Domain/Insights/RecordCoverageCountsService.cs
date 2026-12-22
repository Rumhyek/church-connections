using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// Saves the monthly Coverage counts (ADR 0011). It runs with no Login and works for one named church at a time, so it
/// opens its own context for that church instead of reading the signed-in one, and it is never reached from a page. The
/// counts come from the rules module, as at today and with the church's Fine tuning values, and are written in one
/// transaction so a month is either counted or not. See <see cref="IRecordCoverageCountsService"/>.
/// </summary>
/// <remarks>The scheduled job that calls it is <c>RecordCoverageCountsJob</c> in the host. The rows are <see cref="RuleCoverageCount"/> and <see cref="UncoveredCount"/>; <see cref="GetRuleInsightsService"/> reads them.</remarks>
/// <param name="options">The context options. A context is opened for each church counted, not for the signed-in one.</param>
/// <param name="time">The clock: it says which month is being counted.</param>
/// <param name="logger">Where a church's failure is written. Optional.</param>
public sealed class RecordCoverageCountsService(
    DbContextOptions<ChurchConnectionsContext> options,
    TimeProvider time,
    ILogger<RecordCoverageCountsService>? logger = null) : IRecordCoverageCountsService
{
    /// <inheritdoc />
    public async Task<bool> RecordAsync(int churchId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var month = new DateOnly(today.Year, today.Month, 1);
        var factory = new ChurchContextFactory(options, time, churchId);

        await using var context = await factory.CreateDbContextAsync(cancellationToken);
        if (await context.UncoveredCounts.AnyAsync(c => c.Month == month, cancellationToken))
        {
            return false;
        }

        var loaded = await new LoadCareSnapshotProcessor(factory).LoadAsync(cancellationToken);
        var states = RuleStates.GetStates(loaded.Snapshot, loaded.FineTuning, today).ToLookup(s => s.RuleId);
        foreach (var rule in loaded.Snapshot.Rules)
        {
            var ofRule = states[rule.Id].ToList();
            context.RuleCoverageCounts.Add(new RuleCoverageCount
            {
                RuleId = rule.Id,
                Month = month,
                CoveredCount = ofRule.Count,
                CurrentCount = ofRule.Count(s => s.State == Abstractions.CareList.CareState.Current),
            });
        }

        context.UncoveredCounts.Add(new UncoveredCount { Month = month, Count = RuleCoverage.Uncovered(loaded.Snapshot, today).Count });

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Another copy of the job may have counted this church a moment ago. One count is enough; any other failure goes on up.
            if (await AlreadyCountedAsync(factory, month, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    /// <inheritdoc />
    public async Task<int> RecordForEveryChurchAsync(CancellationToken cancellationToken = default)
    {
        List<int> churchIds;
        await using (var unscoped = ChurchConnectionsContext.ForChurch(options, null, null, time))
        {
            churchIds = await unscoped.Churches.AsNoTracking().OrderBy(c => c.Id).Select(c => c.Id).ToListAsync(cancellationToken);
        }

        var written = 0;
        foreach (var churchId in churchIds)
        {
            try
            {
                if (await RecordAsync(churchId, cancellationToken))
                {
                    written++;
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger?.LogError(exception, "Coverage counts could not be saved for church {ChurchId}; the other churches are not affected.", churchId);
            }
        }

        return written;
    }

    private static async Task<bool> AlreadyCountedAsync(ChurchContextFactory factory, DateOnly month, CancellationToken cancellationToken)
    {
        await using var context = await factory.CreateDbContextAsync(cancellationToken);
        return await context.UncoveredCounts.AnyAsync(c => c.Month == month, cancellationToken);
    }

    /// <summary>Makes contexts for one fixed church, so the snapshot loader can be reused for a church that is not the signed-in one.</summary>
    private sealed class ChurchContextFactory(DbContextOptions<ChurchConnectionsContext> options, TimeProvider time, int churchId) : IDbContextFactory<ChurchConnectionsContext>
    {
        public ChurchConnectionsContext CreateDbContext() => ChurchConnectionsContext.ForChurch(options, churchId, null, time);

        public Task<ChurchConnectionsContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
