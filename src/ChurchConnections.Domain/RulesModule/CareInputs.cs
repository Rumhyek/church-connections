using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// A Rule as the rules module sees it: plain data, no entity. Built from <see cref="Settings.Rule"/> by
/// <see cref="ILoadCareSnapshotProcessor"/>.
/// </summary>
/// <param name="Id">The Rule's identifier.</param>
/// <param name="TeamId">The Team the Rule is for.</param>
/// <param name="Unit">Whether the Rule targets Persons or Households.</param>
/// <param name="Continuity">Who should go.</param>
/// <param name="IntervalDays">How often a Connection is expected, in days.</param>
/// <param name="TookEffectOn">The day the Rule took effect.</param>
/// <param name="AcceptedKindIds">The Kinds that count toward the Rule.</param>
/// <param name="AcceptedReasonIds">The Reasons that count toward the Rule. Empty means any Reason.</param>
/// <param name="CoveredMembershipStatusIds">The Membership statuses the Rule covers.</param>
/// <param name="CoveredCircumstanceTypeIds">The Circumstance types the Rule selects on. Empty means it selects on Membership status alone.</param>
/// <param name="IsDeleted">Whether the Rule is retired. A retired Rule covers no one.</param>
public sealed record RuleInput(
    int Id,
    int TeamId,
    Unit Unit,
    Continuity Continuity,
    int IntervalDays,
    DateOnly TookEffectOn,
    IReadOnlySet<int> AcceptedKindIds,
    IReadOnlySet<int> AcceptedReasonIds,
    IReadOnlySet<int> CoveredMembershipStatusIds,
    IReadOnlySet<int> CoveredCircumstanceTypeIds,
    bool IsDeleted = false);

/// <summary>A Person as the rules module sees it. A Household is the set of Persons that share a <paramref name="HouseholdId"/>.</summary>
/// <param name="Id">The Person's identifier.</param>
/// <param name="HouseholdId">The Household the Person belongs to.</param>
/// <param name="MembershipStatusId">The Person's Membership status.</param>
/// <param name="MembershipStatusSetOn">The day the Membership status was last set.</param>
/// <param name="IsDeleted">Whether the Person is removed. A removed Person is never covered.</param>
public sealed record PersonInput(int Id, int HouseholdId, int MembershipStatusId, DateOnly MembershipStatusSetOn, bool IsDeleted = false);

/// <summary>A Membership status as the rules module sees it.</summary>
/// <param name="Id">The status's identifier.</param>
/// <param name="CountsAsActive">Whether a Person with this status is reported as Uncovered when no Rule covers them.</param>
public sealed record MembershipStatusInput(int Id, bool CountsAsActive);

/// <summary>A Circumstance as the rules module sees it.</summary>
/// <param name="Id">The Circumstance's identifier.</param>
/// <param name="PersonId">The Person it is true of.</param>
/// <param name="CircumstanceTypeId">Its type.</param>
/// <param name="StartDate">The first day it is in force.</param>
/// <param name="ReviewDate">The day a leader is prompted to review it, or <see langword="null"/> for an ongoing Circumstance.</param>
/// <param name="EndDate">The last day it is in force, or <see langword="null"/> while it is still in force.</param>
public sealed record CircumstanceInput(int Id, int PersonId, int CircumstanceTypeId, DateOnly StartDate, DateOnly? ReviewDate, DateOnly? EndDate);

/// <summary>A Team as the rules module sees it.</summary>
/// <param name="Id">The Team's identifier.</param>
/// <param name="Type">How the Team works. It alone decides how who is going is worked out.</param>
/// <param name="CaregiverIds">The Team's Caregivers, in the Team's order. The order breaks ties between equal loads.</param>
public sealed record TeamInput(int Id, TeamType Type, IReadOnlyList<int> CaregiverIds);

/// <summary>A Connection as the rules module sees it.</summary>
/// <param name="Id">The Connection's identifier.</param>
/// <param name="Date">The day it happened.</param>
/// <param name="CaregiverId">The Caregiver.</param>
/// <param name="KindId">The Kind. It still counts when the Kind has since been retired.</param>
/// <param name="ReasonId">The Reason.</param>
/// <param name="Outcome">What came of it. Only <see cref="Outcome.Completed"/> counts.</param>
/// <param name="TeamId">The Team it was made for. It plays no part in whether it counts.</param>
/// <param name="NeedId">The Need it was logged from, or <see langword="null"/>.</param>
/// <param name="VisiteeIds">The Persons who received it.</param>
/// <param name="IsDeleted">Whether it has been removed. A removed Connection counts for nothing.</param>
public sealed record ConnectionInput(
    int Id,
    DateOnly Date,
    int CaregiverId,
    int KindId,
    int ReasonId,
    Outcome Outcome,
    int TeamId,
    int? NeedId,
    IReadOnlyList<int> VisiteeIds,
    bool IsDeleted = false);

/// <summary>A Need as the rules module sees it.</summary>
/// <param name="Id">The Need's identifier.</param>
/// <param name="PersonId">The Person it is for.</param>
/// <param name="TeamId">The one Team it belongs to.</param>
/// <param name="ReasonId">Its Reason.</param>
/// <param name="RaisedOn">The day it was raised.</param>
/// <param name="ClosedOn">The day it was closed by hand, or <see langword="null"/>.</param>
public sealed record NeedInput(int Id, int PersonId, int TeamId, int ReasonId, DateOnly RaisedOn, DateOnly? ClosedOn);

/// <summary>A Standing assignment as the rules module sees it: a Caregiver paired with a Household, or a single Person, on a Team.</summary>
/// <param name="Id">The assignment's identifier.</param>
/// <param name="TeamId">The Team.</param>
/// <param name="CaregiverId">The Caregiver.</param>
/// <param name="HouseholdId">The Household, or <see langword="null"/> for a single-Person exception.</param>
/// <param name="PersonId">The single Person, or <see langword="null"/> for a Household.</param>
/// <param name="IsDeleted">Whether it has been replaced or removed.</param>
public sealed record StandingAssignmentInput(int Id, int TeamId, int CaregiverId, int? HouseholdId, int? PersonId, bool IsDeleted = false);

/// <summary>An Assignment as the rules module sees it: a decision that a Caregiver will make one due Connection.</summary>
/// <param name="Id">The Assignment's identifier.</param>
/// <param name="CaregiverId">The Caregiver who will go.</param>
/// <param name="RuleId">The Rule it is due under, or <see langword="null"/> for a Need.</param>
/// <param name="PersonId">The Person it is due for, under a Person Rule.</param>
/// <param name="HouseholdId">The Household it is due for, under a Household Rule.</param>
/// <param name="NeedId">The Need it is for, in place of a Rule.</param>
/// <param name="MadeOn">The day the decision was made.</param>
/// <param name="IsDeleted">Whether it has been removed.</param>
public sealed record AssignmentInput(int Id, int CaregiverId, int? RuleId, int? PersonId, int? HouseholdId, int? NeedId, DateOnly MadeOn, bool IsDeleted = false);

/// <summary>A Person's Preference as the rules module sees it.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="Kind">What the Person wishes.</param>
/// <param name="NamedCaregiverId">The named Caregiver, for <see cref="PreferenceKind.NamedCaregiver"/>.</param>
public sealed record PreferenceInput(int PersonId, PreferenceKind Kind, int? NamedCaregiverId);
