namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// One row of the Timelines table: a Person, their Household's name, their marks and bands over the span, and their last
/// completed Connection at any time.
/// </summary>
/// <param name="PersonId">The Person.</param>
/// <param name="FirstName">The Person's first name.</param>
/// <param name="LastName">The Person's last name.</param>
/// <param name="HouseholdName">The Household's name, which the page draws quietly under the Person's name.</param>
/// <param name="Marks">Every Connection with the Person from any Team in the span, whatever its Outcome, oldest first. <see cref="TimelineMark.MoodRecorded"/> is true only when the caller may see Mood for this Person.</param>
/// <param name="Bands">The Person's Circumstances that overlap the span, ended ones included, oldest first. A Sensitive one the caller may not see is the neutral label; one the caller may not see at all is absent. An ongoing one ends today.</param>
/// <param name="LastCompleted">The last completed Connection at any time, which may be older than the span, or <see langword="null"/> when there is none.</param>
public sealed record TimelinePerson(
    int PersonId,
    string FirstName,
    string LastName,
    string HouseholdName,
    IReadOnlyList<TimelineMark> Marks,
    IReadOnlyList<TimelineBand> Bands,
    TimelineLastCompleted? LastCompleted)
{
    /// <summary>The Person's name as the page writes it.</summary>
    public string FullName => $"{FirstName} {LastName}";
}

/// <summary>A Person's last completed Connection, which the Last column and the Quietest first order read.</summary>
/// <param name="Date">The day it happened.</param>
/// <param name="KindName">The Kind's name, for the cell's tooltip.</param>
public sealed record TimelineLastCompleted(DateOnly Date, string KindName);
