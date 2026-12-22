namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Where a row sits on a Team's list. A Need is its own rank, above every Overdue row: it is not a state and has no
/// Lateness. The order of the values is the order of the list.
/// </summary>
public enum CareRank
{
    /// <summary>An open Need.</summary>
    Need = 1,

    /// <summary>A Rule's row that is Overdue.</summary>
    Overdue = 2,

    /// <summary>A Rule's row that is Due soon.</summary>
    DueSoon = 3,

    /// <summary>A Rule's row that is Current.</summary>
    Current = 4,
}

/// <summary>Where the Caregiver going for a row comes from.</summary>
public enum GoingSource
{
    /// <summary>Nobody is going.</summary>
    NoOne = 0,

    /// <summary>A Standing assignment, in a Standing Team.</summary>
    StandingAssignment = 1,

    /// <summary>An open Assignment, in a Committee Team.</summary>
    Assignment = 2,
}

/// <summary>One row of a Team's Care list: an open Need, or a Rule of the Team and a Person or Household it covers.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="Rank">Where the row sits.</param>
/// <param name="RuleId">The Rule, or <see langword="null"/> for a Need.</param>
/// <param name="NeedId">The Need, or <see langword="null"/> for a Rule's row.</param>
/// <param name="Subject">The Person or Household the row is for. A Need is for a Person.</param>
/// <param name="State">The state under the Rule, or <see langword="null"/> for a Need.</param>
/// <param name="NeedRaisedOn">The day the Need was raised, or <see langword="null"/> for a Rule's row.</param>
/// <param name="GoingCaregiverId">The Caregiver who is going, or <see langword="null"/> when no one is.</param>
/// <param name="GoingSource">Where <paramref name="GoingCaregiverId"/> comes from.</param>
public sealed record CareRow(
    int TeamId,
    CareRank Rank,
    int? RuleId,
    int? NeedId,
    CareSubject Subject,
    RuleState? State,
    DateOnly? NeedRaisedOn,
    int? GoingCaregiverId,
    GoingSource GoingSource)
{
    /// <summary>A stable text key for the row, the same on every read: <c>need:7</c> or <c>rule:3:person:12</c>. Suggestions are keyed by it.</summary>
    public string Key => NeedId is not null
        ? $"need:{NeedId}"
        : $"rule:{RuleId}:{(Subject.Unit == Abstractions.Settings.Unit.Person ? "person" : "household")}:{Subject.Id}";
}

/// <summary>A Team's rows in list order, with the counts the Team chooser and Home show.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="Rows">Every row of all four ranks: Needs, then Overdue, Due soon and Current. A page takes the ranks it shows.</param>
/// <param name="NeedCount">The number of Need rows.</param>
/// <param name="OverdueCount">The number of Overdue rows.</param>
/// <param name="DueSoonCount">The number of Due soon rows.</param>
/// <param name="CurrentCount">The number of Current rows.</param>
/// <param name="NoOneGoingCount">What the Team has waiting: see <see cref="TeamCare.Waiting"/>. For a Committee Team the Need, Overdue and Due soon rows with no one going; for a Standing Team its Households with no Caregiver yet.</param>
public sealed record TeamCareList(
    int TeamId,
    IReadOnlyList<CareRow> Rows,
    int NeedCount,
    int OverdueCount,
    int DueSoonCount,
    int CurrentCount,
    int NoOneGoingCount);

/// <summary>Why a Caregiver was suggested. A fixed list: a page words each reason, and the module never does.</summary>
public enum SuggestionReason
{
    /// <summary>The Visitee asked for this Caregiver by name.</summary>
    NamedPreference = 1,

    /// <summary>This Caregiver went last time, and the Visitee prefers a familiar Caregiver.</summary>
    WentLastTimeAndPrefersFamiliar = 2,

    /// <summary>This Caregiver has not been, and the Visitee prefers different people.</summary>
    HasNotBeenAndPrefersDifferent = 3,

    /// <summary>This Caregiver has not been recently, and the Visitee prefers different people.</summary>
    HasNotBeenRecentlyAndPrefersDifferent = 4,

    /// <summary>This Caregiver went last time, and the Rule's Continuity is the same Caregiver.</summary>
    WentLastTime = 5,

    /// <summary>It is this Caregiver's turn in the small set.</summary>
    TurnInSmallSet = 6,

    /// <summary>This Caregiver has not been, and the Rule's Continuity is to rotate.</summary>
    HasNotBeen = 7,

    /// <summary>This Caregiver has not been recently, and the Rule's Continuity is to rotate.</summary>
    HasNotBeenRecently = 8,

    /// <summary>This Caregiver holds the least.</summary>
    LightestLoad = 9,

    /// <summary>For a Household with no Caregiver yet: this Caregiver holds the fewest Households.</summary>
    FewestHouseholds = 10,
}

/// <summary>How much one Caregiver already holds: the only figure about a Caregiver the module returns. A load to balance, never a score.</summary>
/// <param name="CaregiverId">The Caregiver.</param>
/// <param name="Load">The number held.</param>
public sealed record CaregiverLoad(int CaregiverId, int Load);

/// <summary>A proposal for who should go. The module only proposes: a person confirms or overrides it.</summary>
/// <param name="RowKey">The <see cref="CareRow.Key"/> of the row it is for, or <c>household:N</c> for a Household with no Caregiver yet.</param>
/// <param name="CaregiverId">The Caregiver suggested.</param>
/// <param name="Reason">Why.</param>
/// <param name="Loads">What each candidate held when the Suggestion was made, in the Team's order.</param>
public sealed record CareSuggestion(string RowKey, int CaregiverId, SuggestionReason Reason, IReadOnlyList<CaregiverLoad> Loads);
