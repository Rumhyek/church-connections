namespace ChurchConnections.Domain.Data;

/// <summary>
/// The one definition of "today" and of which day a moment falls on. There is no time-zone setting and every timestamp is
/// UTC (spec #3), so a day is a UTC day everywhere: the state of a Rule, the future-date limit on a Connection, a review
/// date and an Import's age all agree on which day it is, whatever the server's own zone.
/// </summary>
public static class ChurchDay
{
    /// <summary>Gets today's date from the clock.</summary>
    /// <param name="time">The clock.</param>
    /// <returns>Today, the UTC date.</returns>
    public static DateOnly Today(TimeProvider time) => Of(time.GetUtcNow());

    /// <summary>Gets the day a moment falls on.</summary>
    /// <param name="moment">The moment.</param>
    /// <returns>Its UTC date.</returns>
    public static DateOnly Of(DateTimeOffset moment) => DateOnly.FromDateTime(moment.UtcDateTime);

    /// <summary>Puts a month into words for a heading. The one month-and-year format the Services return.</summary>
    /// <param name="date">Any day of the month.</param>
    /// <returns>For example "December 2026".</returns>
    public static string MonthYear(DateOnly date) => date.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
}
