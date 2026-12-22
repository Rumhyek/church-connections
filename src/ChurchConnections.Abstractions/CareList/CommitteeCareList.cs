using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;

namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Names one due row so that an Assignment can be made, changed or cleared for it: exactly what the Assignment records.
/// A Rule's row sets <see cref="RuleId"/> and one of <see cref="PersonId"/> and <see cref="HouseholdId"/>; a Need's row
/// sets <see cref="NeedId"/> alone.
/// </summary>
/// <param name="RuleId">The Rule the row is due under, or <see langword="null"/> for a Need.</param>
/// <param name="PersonId">The Person, under a Person Rule.</param>
/// <param name="HouseholdId">The Household, under a Household Rule.</param>
/// <param name="NeedId">The Need, or <see langword="null"/> for a Rule's row.</param>
public sealed record CareRowTarget(int? RuleId, int? PersonId, int? HouseholdId, int? NeedId);

/// <summary>The Person or Household a due row is for.</summary>
/// <param name="IsHousehold">Whether it is a Household.</param>
/// <param name="Name">The display name, for example "Pat Quill" or "The Quill household".</param>
/// <param name="PersonId">The Person, or for a Household its first Person, who stands for the row where one Person is needed: the Person page and the Log form.</param>
public sealed record CareListSubject(bool IsHousehold, string Name, int PersonId)
{
    /// <summary>The address of the Person page the name opens.</summary>
    public string PersonHref => $"/people/{PersonId}";
}

/// <summary>A Need as its row shows it.</summary>
/// <param name="Id">The Need's identifier.</param>
/// <param name="Text">What is wanted, or <see langword="null"/> when the Need's Reason is Sensitive and the user may not see it: the row then says only the neutral label in <paramref name="Reason"/>.</param>
/// <param name="Reason">The Need's Reason after field privacy: the Reason, the neutral label for a Sensitive one, or <see langword="null"/> when the Reason field is hidden.</param>
/// <param name="RaisedOn">The day it was raised.</param>
public sealed record CareListNeed(int Id, string? Text, LabelledItem? Reason, DateOnly RaisedOn);

/// <summary>A Rule as its row shows it.</summary>
/// <param name="Id">The Rule's identifier.</param>
/// <param name="Name">The Rule's short name.</param>
/// <param name="Sentence">The Rule written as one sentence, for a tooltip or a caption.</param>
public sealed record CareListRule(int Id, string Name, string Sentence);

/// <summary>A Circumstance as a row shows it, after field privacy.</summary>
/// <param name="Item">The Circumstance type, or the neutral label for a Sensitive one.</param>
/// <param name="MemberName">The Household member it belongs to, set only on a Household row.</param>
public sealed record CareListCircumstance(LabelledItem Item, string? MemberName);

/// <summary>A Connection named in the sentence under a row's Timeline.</summary>
/// <param name="Date">The day it happened.</param>
/// <param name="KindName">How it was made.</param>
/// <param name="CaregiverName">Who made it.</param>
/// <param name="Outcome">What came of it.</param>
public sealed record CareListConnectionSummary(DateOnly Date, string KindName, string CaregiverName, Outcome Outcome);

/// <summary>Who the rules module suggests for a row, and why.</summary>
/// <param name="CaregiverId">The Caregiver suggested.</param>
/// <param name="CaregiverName">The Caregiver's name.</param>
/// <param name="Reason">The reason in words, written to follow "Send [name]".</param>
public sealed record CareListSuggestion(int CaregiverId, string CaregiverName, string Reason);

/// <summary>One row of a Team's Care list agenda.</summary>
/// <param name="Key">A text identifier that stays the same for the life of the page and across reads, such as <c>need:7</c> or <c>rule:3:person:12</c>.</param>
/// <param name="Target">What an Assignment for this row is made against.</param>
/// <param name="Subject">Who the row is for.</param>
/// <param name="Need">The Need, for a Need's row.</param>
/// <param name="Rule">The Rule, for a Rule's row.</param>
/// <param name="State">The state under the Rule, or <see langword="null"/> for a Need. It is Current only for a row logged today and kept on the page.</param>
/// <param name="Due">The day the next Connection is due, or <see langword="null"/> for a Need.</param>
/// <param name="DaysUntilDue">Days from today to <paramref name="Due"/>, negative once Overdue, or <see langword="null"/> for a Need.</param>
/// <param name="Circumstances">The Circumstances in force, each after field privacy.</param>
/// <param name="Connections">Every Connection with the row's Visitees from any Team within the Timeline length, as Timeline marks.</param>
/// <param name="LastCompleted">The last completed Connection even when older than the Timeline length, or <see langword="null"/> when there never was one.</param>
/// <param name="LastAttempt">The latest Connection within the Timeline length that was not completed, or <see langword="null"/>.</param>
/// <param name="CompletedInSpan">How many completed Connections lie within the Timeline length.</param>
/// <param name="GoingCaregiverId">The Caregiver who is going, or <see langword="null"/>.</param>
/// <param name="GoingCaregiverName">The name of the Caregiver who is going.</param>
/// <param name="Suggestion">The Suggestion, set only when no one is going.</param>
/// <param name="LoggedTodayCaregiverId">The Caregiver of a completed Connection made today for this row, or <see langword="null"/> when there is none.</param>
/// <param name="LoggedTodayCaregiverName">The name of the Caregiver in <paramref name="LoggedTodayCaregiverId"/>.</param>
public sealed record CommitteeCareRow(
    string Key,
    CareRowTarget Target,
    CareListSubject Subject,
    CareListNeed? Need,
    CareListRule? Rule,
    CareState? State,
    DateOnly? Due,
    int? DaysUntilDue,
    IReadOnlyList<CareListCircumstance> Circumstances,
    IReadOnlyList<TimelineMark> Connections,
    CareListConnectionSummary? LastCompleted,
    CareListConnectionSummary? LastAttempt,
    int CompletedInSpan,
    int? GoingCaregiverId,
    string? GoingCaregiverName,
    CareListSuggestion? Suggestion,
    int? LoggedTodayCaregiverId,
    string? LoggedTodayCaregiverName)
{
    /// <summary>Whether this is a Need's row.</summary>
    public bool IsNeed => Need is not null;

    /// <summary>Whether a completed Connection was made today for this row.</summary>
    public bool IsLoggedToday => LoggedTodayCaregiverId is not null;
}

/// <summary>A Caregiver on the Team and how much they already hold.</summary>
/// <param name="PersonId">The Caregiver.</param>
/// <param name="Name">The Caregiver's name.</param>
/// <param name="Initials">Two letters for the agenda.</param>
/// <param name="Held">How many Assignments they hold on this Team's Care list now.</param>
public sealed record CareListCaregiver(int PersonId, string Name, string Initials, int Held);

/// <summary>A Committee Team's Care list for a meeting.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="Period">A label for the meeting: the current month. It starts nothing and expires nothing.</param>
/// <param name="NeedCount">Needs among the rows.</param>
/// <param name="OverdueCount">Overdue rows.</param>
/// <param name="DueSoonCount">Due soon rows.</param>
/// <param name="Rows">The due rows in agenda order: Needs, then Overdue by Lateness, then Due soon. Current rows are absent, except rows the page asked to keep that were logged today.</param>
/// <param name="Caregivers">The Team's Caregivers in Team order, each with how many they hold.</param>
/// <param name="TimelineMonths">The Timeline length set in Settings.</param>
/// <param name="Today">The day the list was read for, so the Timeline can draw Today.</param>
/// <param name="MayAssign">Whether the signed-in user may make and clear Assignments: this Team's Coordinator or an Admin.</param>
/// <param name="MayLog">Whether the signed-in user may log a Connection from a row.</param>
public sealed record CommitteeCareList(
    int TeamId,
    string TeamName,
    string Period,
    int NeedCount,
    int OverdueCount,
    int DueSoonCount,
    IReadOnlyList<CommitteeCareRow> Rows,
    IReadOnlyList<CareListCaregiver> Caregivers,
    int TimelineMonths,
    DateOnly Today,
    bool MayAssign,
    bool MayLog);
