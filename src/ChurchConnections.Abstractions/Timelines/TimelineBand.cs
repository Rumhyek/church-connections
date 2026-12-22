namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// A Circumstance as a Timeline draws it: a gold band along the row, named once.
/// </summary>
/// <param name="Label">The Circumstance's name, drawn once at the start of the band.</param>
/// <param name="Start">The first day of the band.</param>
/// <param name="End">
/// The last day of the band: the day the Circumstance ended, or today while it is still in force. A review date never
/// lengthens a band. The chart draws exactly what it is given.
/// </param>
public sealed record TimelineBand(string Label, DateOnly Start, DateOnly End);
