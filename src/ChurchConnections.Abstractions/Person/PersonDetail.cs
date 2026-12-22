using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// Everything the Person page shows, for one Person, already filtered for the caller: what their Role and the Teams
/// they coordinate allow them to see is in it, and nothing else. One call to <see cref="IGetPersonService"/> builds the
/// page. The page composes its sentences from these facts, so no finished wording is in here.
/// </summary>
/// <param name="Id">The Person's identifier.</param>
/// <param name="FirstName">The Person's first name.</param>
/// <param name="FullName">The Person's whole name.</param>
/// <param name="MembershipStatus">The name of the Person's Membership status.</param>
/// <param name="HouseholdId">The Person's Household.</param>
/// <param name="HouseholdName">The name the Household is known by, usually the family name.</param>
/// <param name="Address">The Household's address, or <see langword="null"/> when there is none on file.</param>
/// <param name="Phone">The Person's phone number, or <see langword="null"/> when there is none on file.</param>
/// <param name="Email">The Person's email address, or <see langword="null"/> when there is none on file.</param>
/// <param name="BirthDate">The Person's date of birth, or <see langword="null"/> when there is none on file.</param>
/// <param name="Today">The day the answer was worked out for. Every "days ago" and "in n days" on the page counts from it.</param>
/// <param name="TimelineMonths">The church's Timeline length in months, which the page's Timeline and strip cover.</param>
/// <param name="HouseholdMembers">The other members of the Household, never the Person. Empty for a Household of one.</param>
/// <param name="Rules">One entry for each Rule that covers the Person or their Household, most urgent first.</param>
/// <param name="IsUncovered">Whether the Person has an active Membership status and no Rule covers them or their Household.</param>
/// <param name="OpenNeeds">The Person's open Needs, longest waiting first.</param>
/// <param name="LastSeen">The most recent completed Connection from any Team, or <see langword="null"/> when there is none.</param>
/// <param name="Circumstances">The Circumstances in force that the caller may see, soonest review date first.</param>
/// <param name="Preference">The Person's Preference, or <see langword="null"/> for no Preference.</param>
/// <param name="AsCaregiver">What the Person holds as a Caregiver, or <see langword="null"/> when they are on no Team.</param>
/// <param name="CustomFields">The Custom fields the caller may see, by name. A field the caller may not see is not here and is not counted.</param>
/// <param name="Permissions">What the caller may do on this page.</param>
/// <param name="Options">What the page's forms offer. Every list is empty for a caller who may not use the form.</param>
/// <remarks>Built by <c>GetPersonService</c> in Domain.</remarks>
public sealed record PersonDetail(
    int Id,
    string FirstName,
    string FullName,
    string MembershipStatus,
    int HouseholdId,
    string HouseholdName,
    string? Address,
    string? Phone,
    string? Email,
    DateOnly? BirthDate,
    DateOnly Today,
    int TimelineMonths,
    IReadOnlyList<PersonHouseholdMember> HouseholdMembers,
    IReadOnlyList<PersonRuleEntry> Rules,
    bool IsUncovered,
    IReadOnlyList<PersonNeedEntry> OpenNeeds,
    PersonLastSeen? LastSeen,
    IReadOnlyList<PersonCircumstanceEntry> Circumstances,
    PersonPreferenceEntry? Preference,
    PersonCaregiverPart? AsCaregiver,
    IReadOnlyList<PersonCustomFieldEntry> CustomFields,
    PersonPermissions Permissions,
    PersonFormOptions Options);

/// <summary>A Person named in a statement on the page, with where their own page is.</summary>
/// <param name="Id">The Person's identifier, so the name can open their page.</param>
/// <param name="Name">The Person's whole name.</param>
public sealed record PersonName(int Id, string Name);

/// <summary>Another member of the Person's Household.</summary>
/// <param name="Id">The member's identifier, so the name opens their page.</param>
/// <param name="Name">The member's whole name.</param>
/// <param name="MembershipStatus">The name of the member's Membership status.</param>
public sealed record PersonHouseholdMember(int Id, string Name, string MembershipStatus);

/// <summary>One Rule that covers the Person or their Household, and where the Person stands under it.</summary>
/// <param name="RuleId">The Rule's identifier.</param>
/// <param name="RuleName">The Rule's short name, for example "Home bound visit".</param>
/// <param name="IsHousehold">Whether the Rule's Unit is Household, so the sentence names the Household.</param>
/// <param name="TeamId">The Team the Rule is for.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="State">Current, Due soon or Overdue.</param>
/// <param name="Due">The day the next Connection is due.</param>
/// <param name="DaysUntilDue">Days from today to <paramref name="Due"/>. Negative once Overdue.</param>
/// <param name="LastCompletedOn">The day of the last completed Connection that counted toward the Rule, or <see langword="null"/>.</param>
/// <param name="LastCompletedBy">The Caregiver who made it, or <see langword="null"/> when <paramref name="LastCompletedOn"/> is.</param>
/// <param name="Going">The Caregiver who is going, or <see langword="null"/> when no one is.</param>
/// <param name="GoingIsCaller">Whether <paramref name="Going"/> is the person looking at the page.</param>
/// <param name="Suggested">The Caregiver suggested, only when no one is going, or <see langword="null"/>.</param>
public sealed record PersonRuleEntry(
    int RuleId,
    string RuleName,
    bool IsHousehold,
    int TeamId,
    string TeamName,
    CareState State,
    DateOnly Due,
    int DaysUntilDue,
    DateOnly? LastCompletedOn,
    PersonName? LastCompletedBy,
    PersonName? Going,
    bool GoingIsCaller,
    PersonName? Suggested);

/// <summary>One open Need for the Person.</summary>
/// <param name="NeedId">The Need's identifier.</param>
/// <param name="Text">What is wanted, or <see langword="null"/> when its Reason is Sensitive and the caller has no access to it.</param>
/// <param name="Reason">The Reason, or the neutral label that replaces a Sensitive one. Only absent when the caller may not see Reasons and the Reason is not Sensitive.</param>
/// <param name="TeamId">The one Team the Need belongs to.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="RaisedOn">The day it was raised.</param>
/// <param name="Going">The Caregiver who is going, or <see langword="null"/>.</param>
/// <param name="GoingIsCaller">Whether <paramref name="Going"/> is the person looking at the page.</param>
/// <param name="Suggested">The Caregiver suggested when no one is going, or <see langword="null"/>.</param>
/// <param name="CanClose">Whether the caller may close it by hand: its Team's Coordinator or an Admin.</param>
public sealed record PersonNeedEntry(
    int NeedId,
    string? Text,
    LabelledItem? Reason,
    int TeamId,
    string TeamName,
    DateOnly RaisedOn,
    PersonName? Going,
    bool GoingIsCaller,
    PersonName? Suggested,
    bool CanClose);

/// <summary>The Person's most recent completed Connection.</summary>
/// <param name="Date">The day it happened.</param>
/// <param name="KindName">The Kind's name, for example Visit.</param>
/// <param name="KindPicture">The picture chosen for the Kind.</param>
/// <param name="KindColor">The color chosen for the Kind.</param>
/// <param name="Caregiver">The Caregiver who made it.</param>
/// <param name="TeamName">The Team the Connection was made for.</param>
public sealed record PersonLastSeen(
    DateOnly Date,
    string KindName,
    KindPicture KindPicture,
    KindColor KindColor,
    PersonName Caregiver,
    string TeamName);

/// <summary>A Circumstance in force.</summary>
/// <param name="Id">The Circumstance's identifier, which End and Extend take.</param>
/// <param name="Name">The type's name, or the neutral label that replaces a Sensitive type for a caller without access.</param>
/// <param name="IsReplacement">Whether <paramref name="Name"/> is the neutral label.</param>
/// <param name="IsTemporary">Whether it carries a review date.</param>
/// <param name="Began">The day it began.</param>
/// <param name="ReviewDate">The day a leader is prompted to review it, or <see langword="null"/> for an ongoing one.</param>
/// <param name="UpForReview">Whether it is within the Fine tuning lead time of its review date, or past it.</param>
/// <param name="ExtendDays">The number of days an extension would add: the type's default review period.</param>
public sealed record PersonCircumstanceEntry(
    int Id,
    string Name,
    bool IsReplacement,
    bool IsTemporary,
    DateOnly Began,
    DateOnly? ReviewDate,
    bool UpForReview,
    int ExtendDays);

/// <summary>A Person's Preference.</summary>
/// <param name="Kind">What the Person wishes.</param>
/// <param name="NamedCaregiver">The named Caregiver, for <see cref="PreferenceKind.NamedCaregiver"/>; otherwise <see langword="null"/>.</param>
public sealed record PersonPreferenceEntry(PreferenceKind Kind, PersonName? NamedCaregiver);

/// <summary>What a Person holds as a Caregiver.</summary>
/// <param name="Teams">The Teams they are a Caregiver on.</param>
/// <param name="StandingAssignments">The Households, or single Persons, they hold as Standing assignments.</param>
/// <param name="Assignments">Their current Assignments, in Committee Teams.</param>
public sealed record PersonCaregiverPart(
    IReadOnlyList<string> Teams,
    IReadOnlyList<PersonStandingEntry> StandingAssignments,
    IReadOnlyList<PersonAssignmentEntry> Assignments);

/// <summary>A Standing assignment a Caregiver holds.</summary>
/// <param name="TeamName">The Team it is held on.</param>
/// <param name="Description">What it is for: "The Lindqvar household" or a Person's name.</param>
/// <param name="LinkPersonId">A Person whose page it opens: a member of the Household, because there is no Household page.</param>
public sealed record PersonStandingEntry(string TeamName, string Description, int LinkPersonId);

/// <summary>A current Assignment a Caregiver holds.</summary>
/// <param name="TeamName">The Team it is in.</param>
/// <param name="Who">The Person or Household it is for.</param>
/// <param name="LinkPersonId">A Person whose page it opens.</param>
/// <param name="State">The state under the Rule, or <see langword="null"/> for a Need.</param>
/// <param name="RuleName">The Rule's short name, or <see langword="null"/> for a Need.</param>
/// <param name="NeedText">The Need's text, or <see langword="null"/> for a Rule or when the text is withheld from the caller.</param>
/// <param name="NeedReason">The Need's Reason after privacy (the neutral label when the text is withheld), or <see langword="null"/> for a Rule or when the Reason field is hidden.</param>
public sealed record PersonAssignmentEntry(
    string TeamName,
    string Who,
    int LinkPersonId,
    CareState? State,
    string? RuleName,
    string? NeedText,
    LabelledItem? NeedReason)
{
    /// <summary>Whether the Assignment is for a Need and not for a Rule.</summary>
    public bool IsNeed => State is null;
}

/// <summary>A Custom field and the Person's value for it.</summary>
/// <param name="Name">The field's name.</param>
/// <param name="Value">The value, written as text.</param>
public sealed record PersonCustomFieldEntry(string Name, string Value);

/// <summary>
/// What the caller may do on the page. The page shows or omits controls from these, but each Service refuses the call
/// itself: a hidden control is never the check.
/// </summary>
/// <param name="CanLog">Whether to offer Log a Connection: an Admin, or a Login linked to a Caregiver.</param>
/// <param name="CanChangeCircumstances">Whether the caller may add, end or extend a Circumstance.</param>
/// <param name="CanChangePreference">Whether the caller may change the Preference.</param>
/// <param name="CanRaiseNeed">Whether there is at least one Team the caller may raise a Need for.</param>
/// <param name="CanSetMembershipStatus">Whether the caller may set the Membership status: an Admin.</param>
public sealed record PersonPermissions(
    bool CanLog,
    bool CanChangeCircumstances,
    bool CanChangePreference,
    bool CanRaiseNeed,
    bool CanSetMembershipStatus);

/// <summary>What a Circumstance type offers in the Add form.</summary>
/// <param name="Id">The type's identifier.</param>
/// <param name="Name">The type's name.</param>
/// <param name="IsTemporary">Whether a Circumstance of this type is temporary.</param>
/// <param name="ReviewDays">The default review period in days, or <see langword="null"/> for an ongoing type.</param>
public sealed record PersonCircumstanceOption(int Id, string Name, bool IsTemporary, int? ReviewDays);

/// <summary>A choice of Team, Reason or Membership status.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name shown.</param>
public sealed record PersonChoice(int Id, string Name);

/// <summary>
/// What the page's forms offer, each list only for a caller who may use the form. A Viewer's lists are all empty.
/// </summary>
/// <param name="CircumstanceTypes">The Circumstance types the Person does not already have, by name.</param>
/// <param name="NeedTeams">The Teams the caller may raise a Need for: the Teams they coordinate, or every Team for an Admin.</param>
/// <param name="Reasons">The church's Reasons, by name, without retired ones.</param>
/// <param name="Caregivers">The Caregivers who can be named in a Preference.</param>
/// <param name="MembershipStatuses">The church's Membership statuses. Only an Admin gets them.</param>
public sealed record PersonFormOptions(
    IReadOnlyList<PersonCircumstanceOption> CircumstanceTypes,
    IReadOnlyList<PersonChoice> NeedTeams,
    IReadOnlyList<PersonChoice> Reasons,
    IReadOnlyList<PersonName> Caregivers,
    IReadOnlyList<PersonChoice> MembershipStatuses);
