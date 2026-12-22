using ChurchConnections.Web.Client.Shell;
using System.Globalization;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Web.Client.Person;

namespace ChurchConnections.Web.Client.Timelines;

/// <summary>A Circumstance band placed on the month columns of one row.</summary>
/// <param name="Label">What the band says: the Circumstance, with "since Mar 2025" when it began before the first column.</param>
/// <param name="StartColumn">The month column the band starts in; 0 when the Circumstance began before the span.</param>
/// <param name="StartFraction">How far through that month the band starts, from 0 to 1, so the picture is not rounded to whole months.</param>
/// <param name="EndColumn">The month column the band ends in.</param>
/// <param name="EndFraction">How far through that month the band ends, from 0 to 1.</param>
/// <param name="Level">Which line of the cell the band takes, 0 first, so two Circumstances at once sit one above the other.</param>
public sealed record PlacedBand(string Label, int StartColumn, double StartFraction, int EndColumn, double EndFraction, int Level);

/// <summary>
/// What the Timelines page works out over the rows it has already loaded, so changing the order or the quiet chip costs no
/// trip to the Service. Pure functions: they read their arguments and nothing else.
/// </summary>
/// <remarks>
/// The rows come from <see cref="IGetTimelinesService"/>, which orders and filters nothing. A row is "quiet" over its
/// marks of any Outcome, and "Last" and the Quietest first order look only at completed Connections over all time; the two
/// are kept apart on purpose.
/// </remarks>
public static class TimelinePlanner
{
    /// <summary>How many month columns, the current one included, must be empty for a row to be quiet.</summary>
    public const int QuietMonths = 3;

    /// <summary>How many marks a month's cell shows before the rest are folded into "+N".</summary>
    public const int MaxMarksShown = 3;

    /// <summary>Whether a row has no mark of any Outcome in its last <see cref="QuietMonths"/> month columns, the current one included.</summary>
    /// <param name="row">The row.</param>
    /// <param name="months">The month columns, oldest first.</param>
    /// <returns><see langword="true"/> if it is quiet.</returns>
    public static bool IsQuiet(TimelinePerson row, IReadOnlyList<DateOnly> months)
    {
        var first = months[Math.Max(0, months.Count - QuietMonths)];
        return !row.Marks.Any(m => m.Date >= first);
    }

    /// <summary>Counts the rows with no mark at all in the span, which the result line reports.</summary>
    /// <param name="rows">The rows.</param>
    /// <returns>The count.</returns>
    public static int CountWithNothing(IEnumerable<TimelinePerson> rows) => rows.Count(r => r.Marks.Count == 0);

    /// <summary>Puts the rows in an order. Ties are broken by last name, then first name, then identifier, so the order is stable.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="order">The order.</param>
    /// <returns>The rows, ordered.</returns>
    public static IReadOnlyList<TimelinePerson> Order(IEnumerable<TimelinePerson> rows, TimelineOrder order)
    {
        // A Person with no completed Connection sorts as the day before any date, so Quietest first puts them first.
        static int LastDay(TimelinePerson row) => row.LastCompleted?.Date.DayNumber ?? -1;

        var byName = rows.OrderBy(r => r.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.PersonId)
            .ToList();
        return order switch
        {
            TimelineOrder.AToZ => byName,
            TimelineOrder.MostRecentFirst => byName.OrderByDescending(LastDay).ToList(),
            _ => byName.OrderBy(LastDay).ToList(),
        };
    }

    /// <summary>The sentence that always states the result: "38 Persons, 6 with nothing in 12 months".</summary>
    /// <param name="setCount">The Persons in the set.</param>
    /// <param name="shownCount">The rows showing, fewer than <paramref name="setCount"/> when the quiet chip is on.</param>
    /// <param name="withNothing">The Persons in the set with no mark at all in the span.</param>
    /// <param name="spanMonths">The span in months.</param>
    /// <param name="quietOnly">Whether the quiet chip is on.</param>
    /// <returns>The sentence.</returns>
    public static string ResultLine(int setCount, int shownCount, int withNothing, int spanMonths, bool quietOnly)
    {
        var persons = $"{setCount} {(setCount == 1 ? "Person" : "Persons")}";
        var tail = $"{withNothing} with nothing in {spanMonths} months";
        return quietOnly
            ? $"{shownCount} of {persons} quiet {QuietMonths} months or more, {tail}"
            : $"{persons}, {tail}";
    }

    /// <summary>The last completed Connection in words: "today", "yesterday", "3 weeks ago", "14 months ago" or "none completed".</summary>
    /// <param name="last">The last completed Connection, or <see langword="null"/>.</param>
    /// <param name="today">Today.</param>
    /// <returns>The words.</returns>
    public static string LastInWords(TimelineLastCompleted? last, DateOnly today)
    {
        if (last is null)
        {
            return "none completed";
        }

        var days = today.DayNumber - last.Date.DayNumber;
        return days switch
        {
            <= 0 => "today",
            1 => "yesterday",
            _ => $"{DayWords.Span(days)} ago",
        };
    }

    /// <summary>Puts each mark in its month column, oldest first. A mark that falls outside the columns is left out.</summary>
    /// <param name="row">The row.</param>
    /// <param name="months">The month columns, oldest first.</param>
    /// <returns>One list of marks for each column.</returns>
    public static IReadOnlyList<IReadOnlyList<TimelineMark>> Cells(TimelinePerson row, IReadOnlyList<DateOnly> months)
    {
        var cells = months.Select(_ => new List<TimelineMark>()).ToList();
        foreach (var mark in row.Marks.OrderBy(m => m.Date).ThenBy(m => m.ConnectionId))
        {
            var column = ColumnOf(months, mark.Date);
            if (column >= 0 && column < cells.Count)
            {
                cells[column].Add(mark);
            }
        }

        return cells;
    }

    /// <summary>Places each of a row's bands on the month columns, each on its own level.</summary>
    /// <param name="row">The row.</param>
    /// <param name="months">The month columns, oldest first.</param>
    /// <returns>The placed bands, in the order the row has them.</returns>
    public static IReadOnlyList<PlacedBand> PlaceBands(TimelinePerson row, IReadOnlyList<DateOnly> months)
    {
        var last = months.Count - 1;
        var placed = new List<PlacedBand>();
        foreach (var band in row.Bands)
        {
            var beganBefore = band.Start < months[0];
            var startColumn = beganBefore ? 0 : Math.Min(ColumnOf(months, band.Start), last);
            var startFraction = beganBefore ? 0 : (band.Start.Day - 1) / (double)DateTime.DaysInMonth(band.Start.Year, band.Start.Month);
            var endColumn = Math.Clamp(ColumnOf(months, band.End), 0, last);
            var endFraction = band.End.Day / (double)DateTime.DaysInMonth(band.End.Year, band.End.Month);
            var label = beganBefore ? $"{band.Label} since {band.Start.ToString("MMM yyyy", CultureInfo.InvariantCulture)}" : band.Label;
            placed.Add(new PlacedBand(label, startColumn, startFraction, endColumn, endFraction, placed.Count));
        }

        return placed;
    }

    private static int ColumnOf(IReadOnlyList<DateOnly> months, DateOnly date) =>
        (date.Year - months[0].Year) * 12 + date.Month - months[0].Month;
}
