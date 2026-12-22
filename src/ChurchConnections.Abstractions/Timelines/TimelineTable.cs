namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// The rows of the Timelines table for one set and one span. The Service does not order them or drop the quiet ones, so
/// the page changes order and the quiet chip without asking again.
/// </summary>
/// <param name="SetLabel">What the heading over the table says, for example "We Care Committee's Persons" or "The Pellworth household".</param>
/// <param name="Today">The day the table was read for.</param>
/// <param name="Months">The first day of each month column, oldest first, ending with the current month.</param>
/// <param name="Rows">One row for each Person in the set, in last name then first name order.</param>
public sealed record TimelineTable(
    string SetLabel,
    DateOnly Today,
    IReadOnlyList<DateOnly> Months,
    IReadOnlyList<TimelinePerson> Rows);
