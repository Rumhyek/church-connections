namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// The kinds of set of Persons the Timelines page can look at. Computed when asked for and never stored.
/// </summary>
public enum TimelineSetKind
{
    /// <summary>The Persons a Team's Rules cover. Under a Household Rule, the members of each covered Household.</summary>
    Team = 1,

    /// <summary>The members of the Households a Caregiver holds as Standing assignments, and any single Person held as an exception.</summary>
    CaregiverStanding = 2,

    /// <summary>The members of one Household.</summary>
    Household = 3,

    /// <summary>The Persons who currently have one Circumstance type.</summary>
    CircumstanceType = 4,

    /// <summary>Every Person with an active Membership status.</summary>
    Everyone = 5,
}
