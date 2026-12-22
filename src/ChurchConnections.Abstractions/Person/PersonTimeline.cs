using ChurchConnections.Abstractions.Timelines;

namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// A Person's Connections and Circumstances over the Timeline length, for the page's Timeline and its one-line strip.
/// Both draw the same marks and bands, so they never disagree.
/// </summary>
/// <param name="From">The first day shown: the Timeline length before today.</param>
/// <param name="To">The last day shown: today.</param>
/// <param name="Months">The Timeline length in months.</param>
/// <param name="Marks">Every Connection with the Person from any Team in the span, whatever its Outcome. Mood is flagged only when the caller may see it.</param>
/// <param name="Bands">The Person's Circumstances in the span, ended ones included, with a Sensitive one named by its neutral label for a caller without access.</param>
public sealed record PersonTimeline(
    DateOnly From,
    DateOnly To,
    int Months,
    IReadOnlyList<TimelineMark> Marks,
    IReadOnlyList<TimelineBand> Bands);
