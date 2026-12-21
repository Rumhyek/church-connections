namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// One row of a Timeline: a Person or a Household, with its name, its Connections and its Circumstances.
/// </summary>
/// <param name="Id">An identifier for the row, unique within one chart. It is opaque to the chart.</param>
/// <param name="DisplayName">The name drawn at the left of the row.</param>
/// <param name="NameHref">Where the name links to, or <see langword="null"/> to draw it as plain text.</param>
/// <param name="Marks">The row's Connections. They are drawn on one line in the order of their dates.</param>
/// <param name="Bands">The row's Circumstances, drawn as gold bands.</param>
public sealed record TimelineRow(
    string Id,
    string DisplayName,
    string? NameHref,
    IReadOnlyList<TimelineMark> Marks,
    IReadOnlyList<TimelineBand> Bands);
