using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>Everything the Log form needs, from <see cref="IGetLogConnectionFormService"/>, in one call.</summary>
/// <param name="Choices">The lists the form offers.</param>
/// <param name="Prefill">The answers to start with, or <see langword="null"/> when no Visitee is known yet.</param>
/// <param name="YourDue">The caller's own due Persons, most urgent first, for the empty search. Empty when there is a pre-fill or nothing is due.</param>
/// <param name="Today">The church's day today: what "Today" means, the latest date that may be chosen, and the day "Yesterday" is counted from.</param>
public sealed record LogConnectionForm(LogChoices Choices, LogPrefill? Prefill, IReadOnlyList<LogDueVisitee> YourDue, DateOnly Today);

/// <summary>The lists the Log form offers. They are the church's own and leave out what it has retired.</summary>
/// <param name="Kinds">The Kinds, in the church's order.</param>
/// <param name="Reasons">The Reasons, in the church's order, a Sensitive one as its neutral label for a user without access.</param>
/// <param name="MoodAnchors">The five Anchor words, from the word for face 1 to the word for face 5.</param>
/// <param name="NotesEnabled">Whether the church has Notes on. While off the form has no Note field.</param>
/// <param name="CurrentPersonId">The Person the caller's Login is linked to, or <see langword="null"/>. It marks "(you)" and "By you".</param>
/// <param name="Caregivers">The Caregivers the caller may log for, grouped by Team. For a caller who may log only for themselves it holds only themselves, and the form does not offer the choice.</param>
public sealed record LogChoices(
    IReadOnlyList<LogKindChoice> Kinds,
    IReadOnlyList<LogReasonChoice> Reasons,
    IReadOnlyList<string> MoodAnchors,
    bool NotesEnabled,
    int? CurrentPersonId,
    IReadOnlyList<LogCaregiverGroup> Caregivers);

/// <summary>A Kind as the form shows it: one tile with the Kind's mark and word.</summary>
/// <param name="Id">The Kind's identifier.</param>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture chosen for the Kind.</param>
/// <param name="Color">The color chosen for the Kind.</param>
/// <param name="OffersMood">Whether Mood is offered for a Connection of this Kind.</param>
public sealed record LogKindChoice(int Id, string Name, KindPicture Picture, KindColor Color, bool OffersMood);

/// <summary>A Reason as the form shows it: one chip.</summary>
/// <param name="Id">The Reason's identifier. A chip needs it to say which Reason was chosen, so it is kept for a neutral label too.</param>
/// <param name="Label">The Reason's name, or <see cref="LabelledItem.NeutralLabel"/> for a Sensitive Reason the caller may not see.</param>
/// <param name="IsNeutral">Whether <paramref name="Label"/> is the neutral label standing in for the Reason's name.</param>
public sealed record LogReasonChoice(int Id, string Label, bool IsNeutral);

/// <summary>A Team, as a choice.</summary>
/// <param name="TeamId">The Team's identifier.</param>
/// <param name="Name">The Team's name.</param>
public sealed record LogTeamChoice(int TeamId, string Name);

/// <summary>A Caregiver the caller may log for.</summary>
/// <param name="PersonId">The Caregiver's Person.</param>
/// <param name="Name">The Caregiver's full name.</param>
/// <param name="IsCurrentUser">Whether this is the caller, who is marked "(you)".</param>
/// <param name="Teams">Every Team the Caregiver is on, so the Teams on offer can be worked out afresh when the Caregiver changes.</param>
public sealed record LogCaregiverChoice(int PersonId, string Name, bool IsCurrentUser, IReadOnlyList<LogTeamChoice> Teams);

/// <summary>A Team and the Caregivers of it the caller may log for.</summary>
/// <param name="TeamId">The Team's identifier.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="Caregivers">The Caregivers.</param>
public sealed record LogCaregiverGroup(int TeamId, string TeamName, IReadOnlyList<LogCaregiverChoice> Caregivers);

/// <summary>A Person as the form shows a Visitee: a name with their Household beneath.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="FirstName">The first name, used for a name chip and a Save label.</param>
/// <param name="FullName">The full name.</param>
/// <param name="HouseholdId">The Person's Household.</param>
/// <param name="HouseholdName">The Household's name, for "The [name] household".</param>
public sealed record LogVisitee(int PersonId, string FirstName, string FullName, int HouseholdId, string HouseholdName);

/// <summary>
/// The answers the form starts with. A Connection that is to be corrected starts with its saved values; anything else
/// starts with the defaults Domain decides, so every way into Log gets the same answer.
/// </summary>
/// <param name="Visitee">The Visitee.</param>
/// <param name="OtherMembers">The other members of the Visitee's Household. Empty for a Household of one, when the form shows no "With" row.</param>
/// <param name="IncludedPersonIds">Which of <paramref name="OtherMembers"/> are included. All of them under a Household Rule, none otherwise.</param>
/// <param name="CaregiverId">The Caregiver, or <see langword="null"/> when the caller is none and nobody is assigned, so one has to be chosen.</param>
/// <param name="KindId">The Kind.</param>
/// <param name="Date">The day. Today unless correcting.</param>
/// <param name="ReasonId">The Reason.</param>
/// <param name="Outcome">The Outcome. Completed unless correcting.</param>
/// <param name="ArrivalFace">The face on arrival, when correcting a Connection whose Mood the caller may see.</param>
/// <param name="DepartureFace">The face on leaving, likewise.</param>
/// <param name="Note">The Note, when correcting a Connection whose Note the caller may see.</param>
/// <param name="RuleId">The Rule the Connection satisfies, or <see langword="null"/>.</param>
/// <param name="NeedId">The Need the Connection satisfies, or <see langword="null"/>.</param>
/// <param name="TeamId">The Team the Connection is made for, or <see langword="null"/> when it has to be chosen first.</param>
/// <param name="TeamIsFixed">Whether the Team is the Rule's or the Need's and so is not asked. Teams are asked only when this is <see langword="false"/> and the Caregiver is on more than one.</param>
/// <param name="TeamChoices">The Teams the Caregiver is on, to choose from.</param>
/// <param name="ConnectionId">The Connection being corrected, or <see langword="null"/> when this is a new one.</param>
public sealed record LogPrefill(
    LogVisitee Visitee,
    IReadOnlyList<LogVisitee> OtherMembers,
    IReadOnlyList<int> IncludedPersonIds,
    int? CaregiverId,
    int KindId,
    DateOnly Date,
    int ReasonId,
    Outcome Outcome,
    int? ArrivalFace,
    int? DepartureFace,
    string? Note,
    int? RuleId,
    int? NeedId,
    int? TeamId,
    bool TeamIsFixed,
    IReadOnlyList<LogTeamChoice> TeamChoices,
    int? ConnectionId);

/// <summary>One of the caller's own due Persons, listed under the empty search.</summary>
/// <param name="PersonId">The Person. For a Household row, the Household's first Person.</param>
/// <param name="FullName">The Person's full name.</param>
/// <param name="HouseholdName">The Household's name.</param>
/// <param name="RuleId">The Rule of the row, or <see langword="null"/> for a Need.</param>
/// <param name="NeedId">The Need, or <see langword="null"/> for a Rule's row.</param>
/// <param name="State">The row's state, or <see langword="null"/> for a Need, which is not a state.</param>
/// <param name="DaysUntilDue">Days to the Due date, negative once Overdue, or <see langword="null"/> for a Need.</param>
/// <param name="TeamId">The row's Team.</param>
/// <param name="TeamName">The Team's name.</param>
public sealed record LogDueVisitee(
    int PersonId,
    string FullName,
    string HouseholdName,
    int? RuleId,
    int? NeedId,
    CareState? State,
    int? DaysUntilDue,
    int TeamId,
    string TeamName);
