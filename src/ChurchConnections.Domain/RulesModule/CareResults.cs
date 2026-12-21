using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>A Person or Household a Rule covers on a day, and since when.</summary>
/// <param name="RuleId">The Rule.</param>
/// <param name="Subject">The Person or Household.</param>
/// <param name="CoveredSince">The day the Rule began covering them: the latest of the Rule's effective date, the start of the Circumstance that brought them under it, and the day their Membership status was set.</param>
/// <param name="MatchingPersonIds">The Persons who match the Rule: the Person, or for a Household those of its Persons who match.</param>
public sealed record CoveredSubject(int RuleId, CareSubject Subject, DateOnly CoveredSince, IReadOnlyList<int> MatchingPersonIds);

/// <summary>The most recent Connection that counted toward a Rule.</summary>
/// <param name="ConnectionId">The Connection.</param>
/// <param name="Date">The day it happened.</param>
/// <param name="CaregiverId">The Caregiver who made it.</param>
public sealed record LastCountedConnection(int ConnectionId, DateOnly Date, int CaregiverId);

/// <summary>Where a Person or Household stands under one Rule on a day.</summary>
/// <param name="RuleId">The Rule.</param>
/// <param name="Subject">The Person or Household.</param>
/// <param name="State">Current, Due soon or Overdue.</param>
/// <param name="Due">The day the next Connection is due: the Interval after the last counting Connection, or after Covered since when that is later or there is none.</param>
/// <param name="DaysUntilDue">Days from the day asked about to <paramref name="Due"/>. Negative once Overdue.</param>
/// <param name="Lateness">Days past Due divided by the Interval in days. Zero on the Due date and negative before it.</param>
/// <param name="Last">The last Connection that counted, or <see langword="null"/> if none has.</param>
/// <param name="CoveredSince">The day the Rule began covering them.</param>
public sealed record RuleState(
    int RuleId,
    CareSubject Subject,
    CareState State,
    DateOnly Due,
    int DaysUntilDue,
    double Lateness,
    LastCountedConnection? Last,
    DateOnly CoveredSince);

/// <summary>A temporary Circumstance that is up for review.</summary>
/// <param name="CircumstanceId">The Circumstance.</param>
/// <param name="PersonId">The Person it is true of.</param>
/// <param name="ReviewDate">The day a leader is prompted to review it.</param>
/// <param name="DaysUntilReview">Days from the day asked about to <paramref name="ReviewDate"/>. Negative once it has passed.</param>
public sealed record CircumstanceReview(int CircumstanceId, int PersonId, DateOnly ReviewDate, int DaysUntilReview);

/// <summary>What a change to the Rules would do to Coverage.</summary>
/// <param name="NewlyUncoveredPersonIds">Active Persons who are covered now and would not be.</param>
/// <param name="NewlyCoveredPersonIds">Active Persons who are Uncovered now and would be covered.</param>
public sealed record RuleChangePreview(IReadOnlyList<int> NewlyUncoveredPersonIds, IReadOnlyList<int> NewlyCoveredPersonIds);

/// <summary>The pattern of Continuity a Person or Household actually experienced under a Rule, over their last few counting Connections. What happened, not what the Rule asked for.</summary>
public enum ExperiencedContinuity
{
    /// <summary>One Caregiver made them all.</summary>
    SameCaregiver = 1,

    /// <summary>Two or more Caregivers, with someone repeating.</summary>
    SmallSet = 2,

    /// <summary>Every one was made by a different Caregiver.</summary>
    Rotating = 3,
}

/// <summary>How late a Connection was against the Due date that stood just before it was made.</summary>
public enum LateBand
{
    /// <summary>Made on or before the Due date.</summary>
    OnTime = 1,

    /// <summary>Made after the Due date, by no more than the Fine tuning share of the Interval.</summary>
    LittleLate = 2,

    /// <summary>Made later than that.</summary>
    VeryLate = 3,
}

/// <summary>The late band of one counting Connection.</summary>
/// <param name="ConnectionId">The Connection.</param>
/// <param name="Band">How late it was.</param>
/// <param name="DueDate">The Due date that stood just before it was made.</param>
/// <param name="DaysLate">Days after the Due date, cut at zero.</param>
public sealed record ConnectionLateness(int ConnectionId, LateBand Band, DateOnly DueDate, int DaysLate);
