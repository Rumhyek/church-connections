using ChurchConnections.Abstractions.CareList;

namespace ChurchConnections.Abstractions.People;

/// <summary>The answer to a <see cref="PeopleListQuery"/>: the size of the whole result and the first Households of it.</summary>
/// <param name="HouseholdCount">The number of Households with at least one matching Person, however many are returned.</param>
/// <param name="PersonCount">The number of Persons who match.</param>
/// <param name="Households">The Households to show, by name, as many as were asked for.</param>
public sealed record PeopleList(int HouseholdCount, int PersonCount, IReadOnlyList<PeopleListHousehold> Households);

/// <summary>One Household of the People list, with all its listed members.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="Name">The Household's name, for example Quill. The page writes "The Quill household".</param>
/// <param name="Address">The Household's address, or <see langword="null"/> if the Source system has none. Shown to every Role.</param>
/// <param name="Members">
/// The Household's Persons, in order of identifier. Persons who are not active are left out unless the query included
/// them.
/// </param>
public sealed record PeopleListHousehold(int HouseholdId, string Name, string? Address, IReadOnlyList<PeopleListMember> Members)
{
    /// <summary>How many members match, for "1 of 4 matches".</summary>
    public int MatchCount => Members.Count(m => m.Matches);
}

/// <summary>One Person on a People list row.</summary>
/// <param name="PersonId">The Person, whose page the row opens.</param>
/// <param name="Name">The full name.</param>
/// <param name="Matches">Whether the Person matches the query. Members who do not are drawn quieter.</param>
/// <param name="State">The worst state across every Rule that covers the Person or their Household, or <see langword="null"/> when none does.</param>
/// <param name="IsUncovered">Whether no Rule covers the Person and they are active.</param>
/// <param name="Circumstances">The current Circumstances the caller may see, as chips.</param>
/// <param name="MembershipStatus">The Membership status's name. The page leaves it out when it is Member.</param>
/// <param name="ImportFlagText">What the Import flagged, or <see langword="null"/>. Always <see langword="null"/> for anyone but an Admin.</param>
/// <param name="CaregiverOnTeamNames">The names of the Teams the query pressed that the Person is a Caregiver on. Empty when no Team chip is pressed.</param>
public sealed record PeopleListMember(
    int PersonId,
    string Name,
    bool Matches,
    CareState? State,
    bool IsUncovered,
    IReadOnlyList<PeopleListCircumstance> Circumstances,
    string MembershipStatus,
    string? ImportFlagText,
    IReadOnlyList<string> CaregiverOnTeamNames);

/// <summary>A current Circumstance as a chip on a People row.</summary>
/// <param name="Label">The type's name, or the neutral label for a Sensitive type the caller may not see.</param>
/// <param name="IsReplacement">Whether <paramref name="Label"/> is the neutral label standing in for a Sensitive type.</param>
/// <param name="ReviewDate">The review date when the Circumstance is up for review, otherwise <see langword="null"/>. Ongoing Circumstances never carry one.</param>
/// <param name="ReviewDateHasPassed">Whether <paramref name="ReviewDate"/> is before today, so the page says "review was due" and not "review due".</param>
public sealed record PeopleListCircumstance(string Label, bool IsReplacement, DateOnly? ReviewDate, bool ReviewDateHasPassed);
