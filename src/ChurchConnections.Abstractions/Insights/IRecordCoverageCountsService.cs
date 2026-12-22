namespace ChurchConnections.Abstractions.Insights;

/// <summary>
/// Saves the monthly Coverage counts that Insights draws (ADR 0011): for each Rule in use how many it covers and how many
/// of those are Current, and the church-wide count of Persons no Rule covers. Called by the scheduled job in the host,
/// with no Login, and never by a page. The counts are a history for Insights only; nothing reads them to decide whether
/// someone is due.
/// </summary>
/// <remarks>Implemented in Domain by <c>RecordCoverageCountsService</c>; the job that calls it is <c>RecordCoverageCountsJob</c> in the host.</remarks>
public interface IRecordCoverageCountsService
{
    /// <summary>
    /// Saves this month's counts for one church, as the Rules and Fine tuning values stand today. Safe to repeat: when the
    /// church already has this month's counts nothing is written. Never writes an earlier month, so a month the job
    /// missed stays a gap. A retired Rule gets no row.
    /// </summary>
    /// <param name="churchId">The church.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see langword="true"/> when counts were written, <see langword="false"/> when the month was already counted.</returns>
    Task<bool> RecordAsync(int churchId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves this month's counts for every church. A church that fails does not stop the others; its failure is logged.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>How many churches had counts written.</returns>
    Task<int> RecordForEveryChurchAsync(CancellationToken cancellationToken = default);
}
