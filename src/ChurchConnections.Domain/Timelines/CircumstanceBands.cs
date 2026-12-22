using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Timelines;

/// <summary>
/// The one rule for where a Circumstance's band on a Timeline starts and ends, shared by the Person page and the Timelines
/// page so the same Circumstance is drawn the same way on both.
/// </summary>
internal static class CircumstanceBands
{
    /// <summary>
    /// Makes the band of a Circumstance. An ongoing one, or one still running whatever its review date, ends today; one
    /// that has ended ends on its end date. A review date never lengthens a band.
    /// </summary>
    /// <param name="label">The Circumstance's name or the neutral label, after privacy.</param>
    /// <param name="circumstance">The Circumstance.</param>
    /// <param name="today">Today.</param>
    /// <returns>
    /// The band, or <see langword="null"/> when the Circumstance never covered a day: one added and ended the same day
    /// has an end date before its start.
    /// </returns>
    public static TimelineBand? Of(string label, Circumstance circumstance, DateOnly today)
    {
        var end = circumstance.EndDate is { } ended && ended < today ? ended : today;
        return end < circumstance.StartDate ? null : new TimelineBand(label, circumstance.StartDate, end);
    }
}
