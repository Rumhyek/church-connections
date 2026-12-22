namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// Everything the controls of the Timelines page offer the caller: the sets they can look at with their counts, the
/// Kinds for the key, and where the page starts.
/// </summary>
/// <param name="Teams">A chip for each Team, in the Teams' order.</param>
/// <param name="MyHouseholds">
/// The caller's own Standing assignments, or <see langword="null"/> when they hold none, so there is no such chip.
/// </param>
/// <param name="Everyone">The chip for every Person with an active Membership status.</param>
/// <param name="Caregivers">The "another set" list's Caregivers who hold Standing assignments, other than the caller.</param>
/// <param name="Households">The "another set" list's Households.</param>
/// <param name="CircumstanceTypes">
/// The "another set" list's Circumstance types. A Sensitive type the caller may not see by name is left out, so the list
/// never discloses one.
/// </param>
/// <param name="Kinds">The church's Kinds with their pictures and colors, for the key.</param>
/// <param name="StartingSet">The set the page opens on: the first of the caller's own Teams, else Everyone.</param>
/// <param name="StartingSpanMonths">The span the page opens on: the church's Timeline length.</param>
/// <param name="MoodMayBeSeen">
/// Whether the caller may see Mood for at least some of the Persons they can look at, so the key lists "Mood recorded".
/// </param>
public sealed record TimelineSetList(
    IReadOnlyList<TimelineSetChoice> Teams,
    TimelineSetChoice? MyHouseholds,
    TimelineSetChoice Everyone,
    IReadOnlyList<TimelineSetChoice> Caregivers,
    IReadOnlyList<TimelineSetChoice> Households,
    IReadOnlyList<TimelineSetChoice> CircumstanceTypes,
    IReadOnlyList<TimelineKindKey> Kinds,
    TimelineSet StartingSet,
    int StartingSpanMonths,
    bool MoodMayBeSeen);
