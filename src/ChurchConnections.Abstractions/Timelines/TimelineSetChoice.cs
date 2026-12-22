namespace ChurchConnections.Abstractions.Timelines;

/// <summary>One set the caller can choose on the Timelines page, with the number of Persons in it.</summary>
/// <param name="Set">The set, handed back to <see cref="IGetTimelinesService"/>.</param>
/// <param name="Label">What the chip or list entry says: a Team's name, "My Households", "Everyone", a Caregiver's name, "The Pellworth household" or a Circumstance type's name.</param>
/// <param name="PersonCount">How many Persons <see cref="IGetTimelinesService"/> returns rows for when given the set.</param>
public sealed record TimelineSetChoice(TimelineSet Set, string Label, int PersonCount);
