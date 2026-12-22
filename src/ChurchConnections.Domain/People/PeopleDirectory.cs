using ChurchConnections.Abstractions.CareList;

namespace ChurchConnections.Domain.People;

/// <summary>
/// The church's directory as the People Services see it, for one caller: every Household and Person with what is needed
/// to filter and draw them, after privacy has been applied. Made by <see cref="ILoadPeopleDirectoryProcessor"/>.
/// </summary>
/// <param name="Households">The Households, in no particular order.</param>
/// <param name="Persons">The Persons, in order of identifier. Inactive Persons are included: the caller decides whether to list them.</param>
/// <param name="MembershipStatuses">The Membership statuses, in the order of Settings.</param>
public sealed record PeopleDirectory(
    IReadOnlyList<DirectoryHousehold> Households,
    IReadOnlyList<DirectoryPerson> Persons,
    IReadOnlyList<DirectoryMembershipStatus> MembershipStatuses);

/// <summary>A Household in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The Household.</param>
/// <param name="Name">Its name.</param>
/// <param name="Address">Its address, or <see langword="null"/>.</param>
public sealed record DirectoryHousehold(int Id, string Name, string? Address);

/// <summary>A Membership status in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The status.</param>
/// <param name="Name">Its name.</param>
/// <param name="CountsAsActive">Whether a Person with it is listed without Include inactive.</param>
public sealed record DirectoryMembershipStatus(int Id, string Name, bool CountsAsActive);

/// <summary>A Person in the <see cref="PeopleDirectory"/>.</summary>
/// <param name="Id">The Person.</param>
/// <param name="HouseholdId">Their Household.</param>
/// <param name="Name">Their full name.</param>
/// <param name="MembershipStatusId">Their Membership status.</param>
/// <param name="IsActive">Whether the Membership status counts as active.</param>
/// <param name="MatchesSearch">Whether the Person matches the search text the directory was loaded with. Always <see langword="true"/> when there was none.</param>
/// <param name="State">Their worst state across every Rule that covers them or their Household, or <see langword="null"/>.</param>
public sealed record DirectoryPerson(int Id, int HouseholdId, string Name, int MembershipStatusId, bool IsActive, bool MatchesSearch, CareState? State);
