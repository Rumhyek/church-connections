using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Timelines;

namespace ChurchConnections.Abstractions.MyVisits;

/// <summary>A Caregiver's counts: how many rows are in each rank. A Need is not a state, so it is counted apart.</summary>
/// <param name="Needs">Open Needs of the Team for Persons on the list.</param>
/// <param name="Overdue">Rows that are Overdue.</param>
/// <param name="DueSoon">Rows that are Due soon.</param>
/// <param name="Current">Rows that are Current.</param>
public sealed record MyVisitsCounts(int Needs, int Overdue, int DueSoon, int Current);

/// <summary>
/// How much a Caregiver's list asks of them, as numbers for the page to put in words. Information, never a target:
/// nothing compares it with what the Caregiver has done.
/// </summary>
/// <param name="Held">How many Households or Persons are on the list, each counted once however many Rules cover them.</param>
/// <param name="AllHouseholds">Whether every one of them is a Household.</param>
/// <param name="AllPersons">Whether every one of them is a single Person. Neither this nor <paramref name="AllHouseholds"/> means a mix.</param>
/// <param name="AllVisits">Whether every Rule on the list is for a Visit, so the page says "visits", and otherwise "Connections".</param>
/// <param name="ConnectionsPerYear">The Connections a year the Rules' Intervals imply.</param>
/// <param name="DaysBetween">Roughly how many days that comes to between Connections.</param>
public sealed record MyVisitsPace(int Held, bool AllHouseholds, bool AllPersons, bool AllVisits, double ConnectionsPerYear, int DaysBetween);

/// <summary>A Rule as a My visits row shows it.</summary>
/// <param name="Id">The Rule's identifier.</param>
/// <param name="Name">The Rule's short name.</param>
/// <param name="Sentence">The Rule written as one sentence, for a tooltip.</param>
/// <param name="KindNames">The names of the Kinds the Rule accepts, in the church's order. The first is the one a quick log records.</param>
/// <param name="IsVisit">Whether the Rule is for a Visit alone, so its buttons say "Log a visit" and "Visited today".</param>
public sealed record MyVisitsRule(int Id, string Name, string Sentence, IReadOnlyList<string> KindNames, bool IsVisit);

/// <summary>The last completed Connection that counted toward the row's Rule.</summary>
/// <param name="Date">The day it happened.</param>
/// <param name="CaregiverId">The Caregiver who made it.</param>
/// <param name="CaregiverName">The Caregiver's name.</param>
public sealed record MyVisitsLastVisit(DateOnly Date, int CaregiverId, string CaregiverName);

/// <summary>
/// What "Visited today" records for a row: a completed Connection dated today with the Rule's first accepted Kind and
/// Reason, for the Household's members. The page passes it with the list's Caregiver and the row's Rule to
/// <c>ILogConnectionService</c>. Absent on a Need's row, which has no Rule to take a Kind from.
/// </summary>
/// <param name="VisiteeIds">The Persons visited: the Person, or every member of the Household.</param>
/// <param name="KindId">The Kind.</param>
/// <param name="ReasonId">The Reason.</param>
public sealed record MyVisitsQuickLog(IReadOnlyList<int> VisiteeIds, int KindId, int ReasonId);

/// <summary>One row of a Caregiver's list: a Household or Person under one Rule, or an open Need.</summary>
/// <param name="Key">An identifier that stays the same across reads for the life of the page, such as <c>need:7</c> or <c>rule:3:household:12</c>.</param>
/// <param name="Target">What a link to Log carries: the Rule or Need and the Person or Household.</param>
/// <param name="Subject">Who the row is for; its name opens the Person page and its Person is the one Log pre-fills.</param>
/// <param name="Need">The Need, for a Need's row, with its Reason after field privacy.</param>
/// <param name="Rule">The Rule, for a Rule's row.</param>
/// <param name="State">The state under the Rule, or <see langword="null"/> for a Need or for a Need's row kept after it closed.</param>
/// <param name="Due">The day the next Connection is due, or <see langword="null"/> for a Need.</param>
/// <param name="DaysUntilDue">Days from today to <paramref name="Due"/>, negative once Overdue.</param>
/// <param name="Lateness">Days past Due divided by the Interval, for the ranking, or <see langword="null"/> for a Need.</param>
/// <param name="LastVisit">The last completed Connection that counted toward the Rule, or <see langword="null"/> when there has been none.</param>
/// <param name="Circumstances">The Circumstances in force, each after field privacy and each naming the member it belongs to on a Household.</param>
/// <param name="Connections">Every Connection with the row's Visitees from any Team within the Timeline length, of every Outcome, as Timeline marks.</param>
/// <param name="IsLoggedToday">Whether a completed Connection was logged today that satisfies the row.</param>
/// <param name="QuickLog">What "Visited today" records, or <see langword="null"/> when it is not offered on this row.</param>
public sealed record MyVisitsRow(
    string Key,
    CareRowTarget Target,
    CareListSubject Subject,
    CareListNeed? Need,
    MyVisitsRule? Rule,
    CareState? State,
    DateOnly? Due,
    int? DaysUntilDue,
    double? Lateness,
    MyVisitsLastVisit? LastVisit,
    IReadOnlyList<CareListCircumstance> Circumstances,
    IReadOnlyList<TimelineMark> Connections,
    bool IsLoggedToday,
    MyVisitsQuickLog? QuickLog)
{
    /// <summary>Whether this is a Need's row.</summary>
    public bool IsNeed => Need is not null;
}

/// <summary>One Caregiver's ranked list, or the rows no Caregiver holds yet.</summary>
/// <param name="CaregiverId">The Caregiver, or <see langword="null"/> for the rows no Caregiver holds yet.</param>
/// <param name="CaregiverName">The Caregiver's name, or "No Caregiver yet".</param>
/// <param name="Counts">How many rows are in each rank. They match <paramref name="Rows"/>.</param>
/// <param name="Pace">The pace of the rows under a Rule, or <see langword="null"/> when there are none.</param>
/// <param name="Rows">The rows: Needs, then Overdue by Lateness, then Due soon, then Current by soonest due. All of them; there is no paging.</param>
public sealed record MyVisitsList(int? CaregiverId, string CaregiverName, MyVisitsCounts Counts, MyVisitsPace? Pace, IReadOnlyList<MyVisitsRow> Rows);

/// <summary>A Standing Team's My visits page.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="Period">A label: the current month. It starts nothing and expires nothing.</param>
/// <param name="MayAssign">Whether the signed-in user may assign Households: this Team's Coordinator or an Admin.</param>
/// <param name="Main">
/// The main list: the Caregiver asked for when the Team's Coordinator or an Admin asked, otherwise the signed-in user when
/// they are a Caregiver on the Team, otherwise <see langword="null"/>.
/// </param>
/// <param name="MainIsSignedInUser">Whether the main list is the signed-in user's own.</param>
/// <param name="Others">Every other Caregiver of the Team in Team order, each with their rows. Readable by every Caregiver on the Team and by anyone who may see Care lists.</param>
/// <param name="NoCaregiver">The rows no Caregiver holds yet, or <see langword="null"/> when there are none.</param>
/// <param name="TimelineMonths">The Timeline length set in Settings.</param>
/// <param name="Today">The day the page was read for, so the Timeline can draw Today.</param>
/// <param name="RuleCount">How many Rules the Team has. With more than one, a row names its Rule; with one it is left out.</param>
/// <param name="MayLogOwn">Whether the signed-in user may log on their own list: a Caregiver on the Team, whatever their Role.</param>
/// <param name="MayLogForOthers">Whether the signed-in user may log on another Caregiver's behalf: this Team's Coordinator or an Admin.</param>
public sealed record TeamVisits(
    int TeamId,
    string TeamName,
    string Period,
    bool MayAssign,
    MyVisitsList? Main,
    bool MainIsSignedInUser,
    IReadOnlyList<MyVisitsList> Others,
    MyVisitsList? NoCaregiver,
    int TimelineMonths,
    DateOnly Today,
    int RuleCount,
    bool MayLogOwn,
    bool MayLogForOthers);
