using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Home;

/// <summary>
/// Everything Home shows. The component renders what it is given and makes no Role checks of its own: a part the user
/// should not have is <see langword="null"/>. The Service returns numbers and dates, never sentences.
/// </summary>
/// <param name="Greeting">Who is signed in and what they are responsible for.</param>
/// <param name="ToSee">The user's own rows, or <see langword="null"/> when the user is a Caregiver on no Team.</param>
/// <param name="ToDecide">What is waiting on a decision, or <see langword="null"/> unless the user coordinates a Team or is an Admin.</param>
public sealed record HomeOverview(HomeGreeting Greeting, HomeToSee? ToSee, HomeToDecide? ToDecide);

/// <summary>A Team as Home names it, with its type for the onward links.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="Name">The Team's name.</param>
/// <param name="Type">The Team's own setting: a Committee Team leads to its Care list, a Standing Team to My visits and Households.</param>
public sealed record HomeTeam(int TeamId, string Name, TeamType Type);

/// <summary>The line at the top of Home.</summary>
/// <param name="FirstName">The first name of the Person the Login belongs to, or <see langword="null"/> for a Login with none.</param>
/// <param name="Today">The day Home was read for.</param>
/// <param name="CaregiverTeams">The Teams the user is a Caregiver on.</param>
/// <param name="CoordinatedTeams">The Teams the user coordinates.</param>
public sealed record HomeGreeting(string? FirstName, DateOnly Today, IReadOnlyList<HomeTeam> CaregiverTeams, IReadOnlyList<HomeTeam> CoordinatedTeams);

/// <summary>
/// One Person or Household Home names, and why. A row of a Care list under a Rule, or an open Need. The same shape serves
/// the user's own groups and the rows with no one going.
/// </summary>
/// <param name="SubjectId">The Person's or the Household's identifier, by <paramref name="IsHousehold"/>.</param>
/// <param name="IsHousehold">Whether the row is for a Household.</param>
/// <param name="Name">The Person's full name, or the Household's name such as "The Quill household".</param>
/// <param name="PersonId">The Person whose page the name opens and whom Log is pre-filled with: the Person, or the first Person of a Household.</param>
/// <param name="Team">The Team the row is on.</param>
/// <param name="IsStandingAssignment">Whether the row is the user's by Standing assignment and not by Assignment. Meaningful on the user's own rows.</param>
/// <param name="IsAssignment">Whether the row is somebody's by an Assignment, and so "your Assignment" is true of it on the user's own rows. A row that is the user's only because they logged its Connection, or one nobody is going on, is neither.</param>
/// <param name="IsNeed">Whether the row is an open Need and not a Rule's row.</param>
/// <param name="State">The state under the Rule, or <see langword="null"/> for a Need.</param>
/// <param name="RuleId">The Rule, or <see langword="null"/> for a Need.</param>
/// <param name="RuleName">The Rule's short name, or <see langword="null"/> for a Need.</param>
/// <param name="NeedId">The Need, or <see langword="null"/> for a Rule's row. Log from the row is logged from the Need.</param>
/// <param name="NeedText">What the Need asks, or <see langword="null"/> for a Rule's row.</param>
/// <param name="NeedReason">The Need's Reason after privacy: the neutral label alone when it is Sensitive and the user may not see it, <see langword="null"/> when the Reason field is hidden or the row is no Need.</param>
/// <param name="DaysUntilDue">Days from today to the Due date, negative once late. <see langword="null"/> for a Need.</param>
/// <param name="DaysSinceRaised">Days since the Need was raised, or <see langword="null"/> for a Rule's row.</param>
public sealed record HomeRow(
    int SubjectId,
    bool IsHousehold,
    string Name,
    int PersonId,
    HomeTeam Team,
    bool IsStandingAssignment,
    bool IsAssignment,
    bool IsNeed,
    CareState? State,
    int? RuleId,
    string? RuleName,
    int? NeedId,
    string? NeedText,
    LabelledItem? NeedReason,
    int? DaysUntilDue,
    int? DaysSinceRaised);

/// <summary>The number of rows of a Team that a group does not show, for the onward link "N more on ...".</summary>
/// <param name="Team">The Team.</param>
/// <param name="Hidden">How many of its rows the group does not show.</param>
public sealed record HomeMoreOnTeam(HomeTeam Team, int Hidden);

/// <summary>One of the user's own groups: Needs, Overdue or Due soon, across every Team they are a Caregiver on.</summary>
/// <param name="Total">How many rows the group holds. It is the figure read at the top.</param>
/// <param name="Rows">The first rows, longest waiting or latest first.</param>
/// <param name="More">For each Team with rows left over, how many.</param>
public sealed record HomeOwnGroup(int Total, IReadOnlyList<HomeRow> Rows, IReadOnlyList<HomeMoreOnTeam> More);

/// <summary>The "To see" part: the user's own rows.</summary>
/// <param name="NeedCount">Open Needs that are the user's.</param>
/// <param name="OverdueCount">The user's Overdue rows.</param>
/// <param name="DueSoonCount">The user's Due soon rows.</param>
/// <param name="CurrentCount">The user's Current rows. There is no group for them: the figure leads to the user's list.</param>
/// <param name="Needs">The Needs group.</param>
/// <param name="Overdue">The Overdue group.</param>
/// <param name="DueSoon">The Due soon group.</param>
/// <param name="Teams">The Teams the user is a Caregiver on, in the order of Settings, for the onward links.</param>
/// <param name="CurrentLeadsToTeamId">The Team whose list the Current figure leads to: the user's first Standing Team, otherwise their first Team.</param>
public sealed record HomeToSee(
    int NeedCount,
    int OverdueCount,
    int DueSoonCount,
    int CurrentCount,
    HomeOwnGroup Needs,
    HomeOwnGroup Overdue,
    HomeOwnGroup DueSoon,
    IReadOnlyList<HomeTeam> Teams,
    int CurrentLeadsToTeamId);

/// <summary>
/// What one Team has no one going on: due rows with no Assignment on a Committee Team, Households with no Standing
/// assignment on a Standing Team.
/// </summary>
/// <param name="Team">The Team.</param>
/// <param name="Count">How many. On a Committee Team it is the number the Team chooser shows.</param>
/// <param name="Rows">The first rows.</param>
public sealed record HomeTeamWaiting(HomeTeam Team, int Count, IReadOnlyList<HomeRow> Rows);

/// <summary>A temporary Circumstance that is up for review.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="PersonName">The Person's full name.</param>
/// <param name="Circumstance">The Circumstance after privacy: its type, the neutral label, or <see langword="null"/> when the Circumstance field is hidden.</param>
/// <param name="ReviewDate">The review date.</param>
/// <param name="DaysUntilReview">Days from today to the review date, negative once it has passed.</param>
public sealed record HomeReview(int PersonId, string PersonName, LabelledItem? Circumstance, DateOnly ReviewDate, int DaysUntilReview);

/// <summary>A Person no Rule covers.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="PersonName">The Person's full name.</param>
/// <param name="MembershipStatus">The Person's Membership status.</param>
public sealed record HomeUncovered(int PersonId, string PersonName, string MembershipStatus);

/// <summary>A Person the last Import flagged.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="PersonName">The Person's full name.</param>
/// <param name="Description">What the Import flagged.</param>
public sealed record HomeFlagged(int PersonId, string PersonName, string Description);

/// <summary>The Admin's Import part of "To decide".</summary>
/// <param name="Flagged">The Persons the last Import flagged and a leader has not cleared.</param>
/// <param name="LastImportOn">The date of the last Import, or <see langword="null"/> when there has been none.</param>
/// <param name="DaysSinceLastImport">Days since it, or <see langword="null"/> when there has been none.</param>
/// <param name="ReminderDays">The church's reminder age in days.</param>
/// <param name="IsPastReminder">Whether it is time for a new Import: the last one is older than <paramref name="ReminderDays"/>, or there has been none.</param>
public sealed record HomeImport(
    IReadOnlyList<HomeFlagged> Flagged,
    DateOnly? LastImportOn,
    int? DaysSinceLastImport,
    int ReminderDays,
    bool IsPastReminder);

/// <summary>The "To decide" part.</summary>
/// <param name="Teams">One entry per Team the user coordinates, or per Team in the church for an Admin, in the order of Settings.</param>
/// <param name="Review">Circumstances up for review, soonest review date first. Church-wide.</param>
/// <param name="Uncovered">Persons no Rule covers. Church-wide.</param>
/// <param name="Import">The Import part, or <see langword="null"/> unless the user is an Admin.</param>
public sealed record HomeToDecide(
    IReadOnlyList<HomeTeamWaiting> Teams,
    IReadOnlyList<HomeReview> Review,
    IReadOnlyList<HomeUncovered> Uncovered,
    HomeImport? Import);
