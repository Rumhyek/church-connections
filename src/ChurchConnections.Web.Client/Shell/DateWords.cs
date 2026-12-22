using System.Globalization;

namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// The one way a date is put into words on any page, so the same day never reads two ways: "5 Dec 2026", "5 Dec" when it is in
/// the year of the day it is read against, and "December 2026" for a month.
/// </summary>
public static class DateWords
{
    /// <summary>A date in full.</summary>
    /// <param name="date">The date.</param>
    /// <returns>For example "5 Dec 2026".</returns>
    public static string Full(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>A date without its year when it is in the year of the day it is read against.</summary>
    /// <param name="date">The date.</param>
    /// <param name="relativeTo">Today, or the day printed.</param>
    /// <returns>For example "5 Dec", or "5 Dec 2025" for a date in another year.</returns>
    public static string Short(DateOnly date, DateOnly relativeTo) => date.Year == relativeTo.Year ? date.ToString("d MMM", CultureInfo.InvariantCulture) : Full(date);

    /// <summary>A month.</summary>
    /// <param name="date">Any day of the month.</param>
    /// <returns>For example "December 2026".</returns>
    public static string MonthYear(DateOnly date) => date.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
