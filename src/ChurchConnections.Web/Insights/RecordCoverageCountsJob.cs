using ChurchConnections.Abstractions.Insights;

namespace ChurchConnections.Web.Insights;

/// <summary>
/// The scheduled task that saves the monthly Coverage counts (ADR 0011). It starts when the application does and looks
/// every few hours, with no one signed in and whether or not anyone is using the application. The count it asks for is
/// idempotent: the first look in a new month writes that month's counts (normally on the first day, or whenever the
/// application first runs in the month) and every later look in the same month writes nothing, so the schedule does not
/// have to be exact. A month the application was not running for stays a gap.
/// </summary>
/// <remarks>The work is done by <see cref="IRecordCoverageCountsService"/>; this class only decides when to ask.</remarks>
/// <param name="scopes">Makes the scope each look runs in.</param>
/// <param name="logger">Where a failed look is written.</param>
public sealed class RecordCoverageCountsJob(IServiceScopeFactory scopes, ILogger<RecordCoverageCountsJob> logger) : BackgroundService
{
    /// <summary>How long to wait between looks.</summary>
    public static readonly TimeSpan Every = TimeSpan.FromHours(6);

    /// <summary>How long after the application starts the first look is made, so start-up is not slowed.</summary>
    public static readonly TimeSpan FirstLookAfter = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstLookAfter, stoppingToken);
            using var timer = new PeriodicTimer(Every);
            do
            {
                await LookAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The application is stopping.
        }
    }

    private async Task LookAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var written = await scope.ServiceProvider.GetRequiredService<IRecordCoverageCountsService>().RecordForEveryChurchAsync(cancellationToken);
            if (written > 0)
            {
                logger.LogInformation("Saved this month's Coverage counts for {Churches} church(es).", written);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A database that is not reachable or not migrated yet must not stop the application; the next look tries again.
            logger.LogError(exception, "The monthly Coverage counts could not be saved.");
        }
    }
}
