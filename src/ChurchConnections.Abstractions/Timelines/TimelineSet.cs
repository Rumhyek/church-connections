namespace ChurchConnections.Abstractions.Timelines;

/// <summary>A set of Persons to draw on the Timelines page, named by its kind and the thing it is made from.</summary>
/// <param name="Kind">What sort of set it is.</param>
/// <param name="Id">
/// The Team, Caregiver (a Person), Household or Circumstance type the set is made from, or <see langword="null"/> for
/// <see cref="TimelineSetKind.Everyone"/>.
/// </param>
public sealed record TimelineSet(TimelineSetKind Kind, int? Id)
{
    /// <summary>Every Person with an active Membership status.</summary>
    public static TimelineSet Everyone { get; } = new(TimelineSetKind.Everyone, null);

    /// <summary>Makes the set of a Team's Persons.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>The set.</returns>
    public static TimelineSet OfTeam(int teamId) => new(TimelineSetKind.Team, teamId);

    /// <summary>Makes the set of a Caregiver's Standing assignments. The caller's own is "My Households".</summary>
    /// <param name="caregiverId">The Caregiver, a Person.</param>
    /// <returns>The set.</returns>
    public static TimelineSet OfCaregiverStanding(int caregiverId) => new(TimelineSetKind.CaregiverStanding, caregiverId);

    /// <summary>Makes the set of one Household's members.</summary>
    /// <param name="householdId">The Household.</param>
    /// <returns>The set.</returns>
    public static TimelineSet OfHousehold(int householdId) => new(TimelineSetKind.Household, householdId);

    /// <summary>Makes the set of Persons who currently have a Circumstance type.</summary>
    /// <param name="circumstanceTypeId">The Circumstance type.</param>
    /// <returns>The set.</returns>
    public static TimelineSet OfCircumstanceType(int circumstanceTypeId) => new(TimelineSetKind.CircumstanceType, circumstanceTypeId);
}
