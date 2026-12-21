namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// A Circumstance as a Timeline draws it: a gold band along the row, named once.
/// </summary>
/// <param name="Label">The Circumstance's name, drawn once at the start of the band.</param>
/// <param name="Start">The first day of the band.</param>
/// <param name="End">
/// The last day of the band. The caller chooses it: for a temporary Circumstance it may be the review date when that
/// is still ahead, and today otherwise. The chart draws exactly what it is given.
/// </param>
public sealed record TimelineBand(string Label, DateOnly Start, DateOnly End);
