using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Web.Client.Timelines;

namespace ChurchConnections.Tests.Timelines;

/// <summary>The pure functions the Timelines page applies over the rows it has loaded, tested over invented rows.</summary>
public class TimelinePlannerTests
{
    private static readonly DateOnly Today = new(2026, 12, 20);

    // Twelve months, January to December 2026.
    private static readonly IReadOnlyList<DateOnly> Months = Enumerable.Range(1, 12).Select(m => new DateOnly(2026, m, 1)).ToList();

    private static TimelineMark Mark(int id, DateOnly date, Outcome outcome = Outcome.Completed) =>
        new(id, date, KindPicture.House, KindColor.Indigo, "Visit", outcome, "Rue Dunmere", false);

    private static TimelinePerson Row(
        int id, string first, string last, DateOnly? lastCompleted = null, TimelineMark[]? marks = null, TimelineBand[]? bands = null) =>
        new(id, first, last, last, marks ?? [], bands ?? [], lastCompleted is { } date ? new TimelineLastCompleted(date, "Visit") : null);

    [Fact]
    public void A_row_with_no_mark_in_the_last_three_months_is_quiet()
    {
        var row = Row(1, "Olga", "Ashdown", marks: [Mark(1, new DateOnly(2026, 8, 30))]);

        Assert.True(TimelinePlanner.IsQuiet(row, Months));
    }

    [Fact]
    public void A_mark_in_the_current_month_or_the_third_month_back_makes_a_row_not_quiet()
    {
        Assert.False(TimelinePlanner.IsQuiet(Row(1, "Olga", "Ashdown", marks: [Mark(1, new DateOnly(2026, 12, 2))]), Months));
        Assert.False(TimelinePlanner.IsQuiet(Row(1, "Olga", "Ashdown", marks: [Mark(1, new DateOnly(2026, 10, 1))]), Months));
        Assert.True(TimelinePlanner.IsQuiet(Row(1, "Olga", "Ashdown", marks: [Mark(1, new DateOnly(2026, 9, 30))]), Months));
    }

    [Fact]
    public void An_attempted_Connection_in_the_last_three_months_makes_a_row_not_quiet_but_does_not_change_Last()
    {
        var row = Row(1, "Olga", "Ashdown", lastCompleted: new DateOnly(2026, 3, 20), marks: [Mark(1, new DateOnly(2026, 12, 1), Outcome.Attempted)]);

        Assert.False(TimelinePlanner.IsQuiet(row, Months));
        Assert.Equal("9 months ago", TimelinePlanner.LastInWords(row.LastCompleted, Today));
    }

    [Fact]
    public void A_span_shorter_than_three_months_judges_the_months_there_are()
    {
        var twoMonths = Months.Skip(10).ToList();

        Assert.True(TimelinePlanner.IsQuiet(Row(1, "Olga", "Ashdown"), twoMonths));
        Assert.False(TimelinePlanner.IsQuiet(Row(1, "Olga", "Ashdown", marks: [Mark(1, new DateOnly(2026, 11, 5))]), twoMonths));
    }

    [Fact]
    public void Quietest_first_puts_a_Person_with_no_completed_Connection_first_then_the_oldest_with_ties_by_last_name()
    {
        var rows = new[]
        {
            Row(1, "Ann", "Zane", new DateOnly(2026, 11, 1)),
            Row(2, "Bea", "Yarrow", new DateOnly(2026, 1, 5)),
            Row(3, "Cy", "Quill"),
            Row(4, "Di", "Abbott", new DateOnly(2026, 1, 5)),
        };

        Assert.Equal([3, 4, 2, 1], TimelinePlanner.Order(rows, TimelineOrder.QuietestFirst).Select(r => r.PersonId));
    }

    [Fact]
    public void A_to_Z_is_last_name_then_first_name()
    {
        var rows = new[] { Row(1, "Zed", "Abbott"), Row(2, "Amy", "Abbott"), Row(3, "Bo", "Aaron") };

        Assert.Equal([3, 2, 1], TimelinePlanner.Order(rows, TimelineOrder.AToZ).Select(r => r.PersonId));
    }

    [Fact]
    public void Most_recent_first_is_the_reverse_on_the_date_with_ties_by_last_name_and_a_Person_with_none_last()
    {
        var rows = new[]
        {
            Row(1, "Ann", "Zane", new DateOnly(2026, 11, 1)),
            Row(2, "Bea", "Yarrow", new DateOnly(2026, 11, 1)),
            Row(3, "Cy", "Quill"),
            Row(4, "Di", "Abbott", new DateOnly(2026, 12, 1)),
        };

        Assert.Equal([4, 2, 1, 3], TimelinePlanner.Order(rows, TimelineOrder.MostRecentFirst).Select(r => r.PersonId));
    }

    [Theory]
    [InlineData(38, 38, 6, 12, false, "38 Persons, 6 with nothing in 12 months")]
    [InlineData(38, 9, 6, 12, true, "9 of 38 Persons quiet 3 months or more, 6 with nothing in 12 months")]
    [InlineData(1, 1, 0, 6, false, "1 Person, 0 with nothing in 6 months")]
    [InlineData(38, 38, 2, 24, false, "38 Persons, 2 with nothing in 24 months")]
    public void The_result_line_states_the_counts_and_follows_the_span_and_the_quiet_chip(int set, int shown, int nothing, int span, bool quiet, string expected) =>
        Assert.Equal(expected, TimelinePlanner.ResultLine(set, shown, nothing, span, quiet));

    [Fact]
    public void Rows_with_nothing_are_those_with_no_mark_of_any_Outcome_in_the_span()
    {
        var rows = new[]
        {
            Row(1, "Ann", "Zane"),
            Row(2, "Bea", "Yarrow", marks: [Mark(1, new DateOnly(2026, 5, 1), Outcome.Declined)]),
            Row(3, "Cy", "Quill", new DateOnly(2020, 1, 1)),
        };

        Assert.Equal(2, TimelinePlanner.CountWithNothing(rows));
    }

    [Theory]
    [InlineData("2026-12-20", "today")]
    [InlineData("2026-12-19", "yesterday")]
    [InlineData("2026-12-15", "5 days ago")]
    [InlineData("2026-11-29", "3 weeks ago")]
    [InlineData("2025-10-20", "14 months ago")]
    [InlineData("2023-12-20", "3 years ago")]
    public void Last_is_the_last_completed_Connection_in_words(string date, string expected) =>
        Assert.Equal(expected, TimelinePlanner.LastInWords(new TimelineLastCompleted(DateOnly.Parse(date), "Visit"), Today));

    [Fact]
    public void Last_reads_none_completed_when_there_is_none()
    {
        Assert.Equal("none completed", TimelinePlanner.LastInWords(null, Today));
    }

    [Fact]
    public void Cells_hold_each_months_marks_oldest_first_and_an_empty_month_holds_none()
    {
        var row = Row(1, "Olga", "Ashdown", marks:
        [
            Mark(1, new DateOnly(2026, 3, 9)), Mark(2, new DateOnly(2026, 3, 2)), Mark(3, new DateOnly(2026, 12, 20)), Mark(4, new DateOnly(2025, 12, 31)),
        ]);

        var cells = TimelinePlanner.Cells(row, Months);

        Assert.Equal(12, cells.Count);
        Assert.Equal([2, 1], cells[2].Select(m => m.ConnectionId));
        Assert.Equal([3], cells[11].Select(m => m.ConnectionId));
        Assert.Empty(cells[0]);
        // A mark outside the columns is dropped, not squeezed into the first one.
        Assert.Equal(3, cells.Sum(c => c.Count));
    }

    [Fact]
    public void A_band_starts_in_its_column_at_the_fraction_of_the_month_where_the_Circumstance_began()
    {
        var row = Row(1, "Olga", "Ashdown", bands: [new TimelineBand("Home bound", new DateOnly(2026, 6, 16), Today)]);

        var band = Assert.Single(TimelinePlanner.PlaceBands(row, Months));

        Assert.Equal(("Home bound", 5), (band.Label, band.StartColumn));
        Assert.Equal(0.5, band.StartFraction, precision: 6);
        Assert.Equal(11, band.EndColumn);
    }

    [Fact]
    public void A_band_that_began_before_the_span_starts_at_the_first_column_and_says_since_when()
    {
        var row = Row(1, "Olga", "Ashdown", bands: [new TimelineBand("Home bound", new DateOnly(2025, 3, 10), Today)]);

        var band = Assert.Single(TimelinePlanner.PlaceBands(row, Months));

        Assert.Equal((0, 0.0, "Home bound since Mar 2025"), (band.StartColumn, band.StartFraction, band.Label));
    }

    [Fact]
    public void An_ended_band_stops_where_it_ended_and_two_bands_take_two_levels()
    {
        var row = Row(1, "Olga", "Ashdown", bands:
        [
            new TimelineBand("In hospital", new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 14)),
            new TimelineBand("Home bound", new DateOnly(2026, 2, 10), Today),
        ]);

        var bands = TimelinePlanner.PlaceBands(row, Months);

        Assert.Equal([0, 1], bands.Select(b => b.Level));
        Assert.Equal(1, bands[0].EndColumn);
        Assert.Equal(0.5, bands[0].EndFraction, precision: 6);
        Assert.Equal(11, bands[1].EndColumn);
    }
}
