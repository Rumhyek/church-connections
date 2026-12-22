namespace ChurchConnections.Abstractions.People;

/// <summary>
/// What the People page's chips need: the attention counts and the groups of More filters, each choice with a count of
/// Persons. The counts describe the whole listed directory and do not change as chips are pressed. Made by
/// <see cref="IGetPeopleFiltersService"/>.
/// </summary>
/// <param name="UncoveredCount">Persons who are Uncovered.</param>
/// <param name="UpForReviewCount">Persons with a temporary Circumstance up for review that the caller may see.</param>
/// <param name="FlaggedByImportCount">Persons the Import flagged, or <see langword="null"/> for anyone but an Admin, for whom the chip is absent.</param>
/// <param name="MembershipStatuses">The Membership statuses, in the order of Settings. Inactive ones are offered only when inactive Persons are included.</param>
/// <param name="CircumstanceTypes">The Circumstance types the caller may filter on. A Sensitive type is absent for a caller without access to it.</param>
/// <param name="Teams">The Teams, each counting its Caregivers.</param>
public sealed record PeopleFilters(
    int UncoveredCount,
    int UpForReviewCount,
    int? FlaggedByImportCount,
    IReadOnlyList<PeopleFilterChoice> MembershipStatuses,
    IReadOnlyList<PeopleFilterChoice> CircumstanceTypes,
    IReadOnlyList<PeopleFilterChoice> Teams);

/// <summary>One chip of a More filters group.</summary>
/// <param name="Id">The Membership status, Circumstance type or Team.</param>
/// <param name="Label">Its name.</param>
/// <param name="PersonCount">How many listed Persons it applies to.</param>
public sealed record PeopleFilterChoice(int Id, string Label, int PersonCount);
