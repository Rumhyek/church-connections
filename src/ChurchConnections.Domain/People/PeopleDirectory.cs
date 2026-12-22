using ChurchConnections.Abstractions.CareList;

namespace ChurchConnections.Domain.People;

/// <summary>
/// The church's directory as the People Services see it, for one caller: every Household and Person with what is needed
/// to filter and draw them, after privacy has been applied. Made by <see cref="ILoadPeopleDirectoryProcessor"/>.
/// </summary>
/// <param name="CanSeeImportFlags">Whether the caller is an Admin, the only Role that sees what the Import flagged.</param>
/// <param name="Households">The Households, in no particular order.</param>
/// <param name="Persons">The Persons, in order of identifier. Inactive Persons are included: the caller decides whether to list them.</param>
/// <param name="MembershipStatuses">The Membership statuses, in the order of Settings.</param>
/// <param name="CircumstanceTypes">The Circumstance types the caller may filter on: those whose name they see in full, whatever Team a Person is on. In the order of Settings.</param>
/// <param name="Teams">The Teams, in the order of Settings.</param>
public sealed record PeopleDirectory(
    bool CanSeeImportFlags,
    IReadOnlyList<DirectoryHousehold> Households,
    IReadOnlyList<DirectoryPerson> Persons,
    IReadOnlyList<DirectoryMembershipStatus> MembershipStatuses,
    IReadOnlyList<DirectoryCircumstanceType> CircumstanceTypes,
    IReadOnlyList<DirectoryTeam> Teams);

/// <summary>A Circumstance type the caller may filter on, in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The type.</param>
/// <param name="Name">Its name.</param>
public sealed record DirectoryCircumstanceType(int Id, string Name);

/// <summary>A Team in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The Team.</param>
/// <param name="Name">Its name.</param>
public sealed record DirectoryTeam(int Id, string Name);

/// <summary>A Household in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The Household.</param>
/// <param name="Name">Its name.</param>
/// <param name="Address">Its address, or <see langword="null"/>.</param>
public sealed record DirectoryHousehold(int Id, string Name, string? Address);

/// <summary>A Membership status in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The status.</param>
/// <param name="Name">Its name.</param>
/// <param name="CountsAsActive">Whether a Person with it is listed without Include inactive.</param>
/// <param name="IsDeleted">Whether the status is retired. A retired status is not offered as a chip.</param>
public sealed record DirectoryMembershipStatus(int Id, string Name, bool CountsAsActive, bool IsDeleted);

/// <summary>
/// A Person in the <see cref="PeopleDirectory"/>.
/// </summary>
/// <param name="Id">The Person.</param>
/// <param name="HouseholdId">Their Household.</param>
/// <param name="Name">Their full name.</param>
/// <param name="MembershipStatusId">Their Membership status.</param>
/// <param name="CountsAsActive">Whether the Membership status counts as active.</param>
/// <param name="MatchesSearch">Whether the Person matches the search text the directory was loaded with. Always <see langword="true"/> when there was none.</param>
/// <param name="State">Their worst state across every Rule that covers them or their Household, or <see langword="null"/>.</param>
/// <param name="IsUncovered">Whether no Rule covers them and they are active.</param>
/// <param name="IsUpForReview">Whether one of the Circumstances the caller may see is up for review.</param>
/// <param name="ImportFlagText">What the standing Import flags say, or <see langword="null"/>. Always <see langword="null"/> unless the caller is an Admin.</param>
/// <param name="Circumstances">The current Circumstances the caller may see, in the order they started.</param>
/// <param name="CaregiverTeamIds">The Teams the Person is a Caregiver on.</param>
public sealed record DirectoryPerson(
    int Id,
    int HouseholdId,
    string Name,
    int MembershipStatusId,
    bool CountsAsActive,
    bool MatchesSearch,
    CareState? State,
    bool IsUncovered,
    bool IsUpForReview,
    string? ImportFlagText,
    IReadOnlyList<DirectoryCircumstance> Circumstances,
    IReadOnlyList<int> CaregiverTeamIds)
{
    /// <summary>Whether the last Import flagged the Person and the caller may know it.</summary>
    public bool IsFlaggedByImport => ImportFlagText is not null;
}

/// <summary>A current Circumstance of a Person, after privacy.</summary>
/// <param name="TypeId">The Circumstance type, or <see langword="null"/> for the neutral label that replaces a Sensitive type the caller may not see.</param>
/// <param name="Label">The type's name, or the neutral label.</param>
/// <param name="IsReplacement">Whether <paramref name="Label"/> is the neutral label.</param>
/// <param name="ReviewDate">The review date when it is up for review, otherwise <see langword="null"/>.</param>
/// <param name="ReviewDateHasPassed">Whether <paramref name="ReviewDate"/> is before today.</param>
public sealed record DirectoryCircumstance(int? TypeId, string Label, bool IsReplacement, DateOnly? ReviewDate, bool ReviewDateHasPassed);
