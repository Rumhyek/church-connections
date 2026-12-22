using ChurchConnections.Abstractions.CareList;

namespace ChurchConnections.Abstractions.People;

/// <summary>
/// What the People page asks <see cref="IGetPeopleListService"/> for: the search text, the chips that are pressed, and how
/// many Households to return. Within one group of chips a Person matches if any pressed chip applies; across groups
/// every group with a pressed chip must match, and the search text too.
/// </summary>
/// <param name="SearchText">Part of a Person's name, in any letter case. Empty or blank means no search.</param>
/// <param name="AttentionFilters">The pressed attention chips.</param>
/// <param name="States">The pressed state chips. A Person matches by their worst state; a Person with no state matches none.</param>
/// <param name="MembershipStatusIds">The pressed Membership status chips.</param>
/// <param name="CircumstanceTypeIds">The pressed Circumstance chips. A type the caller may not see in full is refused.</param>
/// <param name="TeamIds">The pressed Team chips: Persons who are a Caregiver on any of them.</param>
/// <param name="IncludeInactive">
/// Whether Persons whose Membership status is not active are listed. It widens the list and is not a filter. While it is
/// <see langword="false"/> such a Person is not listed, not counted and not matched by anything.
/// </param>
/// <param name="HouseholdsToReturn">How many Households to return, in name order. The counts always cover every match.</param>
public sealed record PeopleListQuery(
    string? SearchText = null,
    IReadOnlySet<PeopleAttentionFilter>? AttentionFilters = null,
    IReadOnlySet<CareState>? States = null,
    IReadOnlySet<int>? MembershipStatusIds = null,
    IReadOnlySet<int>? CircumstanceTypeIds = null,
    IReadOnlySet<int>? TeamIds = null,
    bool IncludeInactive = false,
    int HouseholdsToReturn = 15)
{
    /// <summary>Whether anything narrows the list: search text or any pressed chip other than Include inactive.</summary>
    public bool IsNarrowed =>
        !string.IsNullOrWhiteSpace(SearchText)
        || AttentionFilters is { Count: > 0 }
        || States is { Count: > 0 }
        || MembershipStatusIds is { Count: > 0 }
        || CircumstanceTypeIds is { Count: > 0 }
        || TeamIds is { Count: > 0 };
}
