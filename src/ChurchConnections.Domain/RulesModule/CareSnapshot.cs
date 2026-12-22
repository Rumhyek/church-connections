namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Everything the rules module needs to know about one church, loaded and held still: the input of every function in
/// the module. The module reads nothing else, so the same snapshot, Fine tuning values and day always give the same
/// answer.
/// </summary>
/// <remarks>
/// Loaded by <see cref="ILoadCareSnapshotProcessor"/>. The monthly Coverage counts are deliberately not part of it: the
/// module never reads them. Every list may be empty.
/// </remarks>
public sealed record CareSnapshot
{
    /// <summary>A snapshot with nothing in it.</summary>
    public static CareSnapshot Empty { get; } = new();

    /// <summary>The Rules.</summary>
    public IReadOnlyList<RuleInput> Rules { get; init; } = [];

    /// <summary>The Persons. A Household is the Persons that share a Household identifier.</summary>
    public IReadOnlyList<PersonInput> Persons { get; init; } = [];

    /// <summary>The Membership statuses.</summary>
    public IReadOnlyList<MembershipStatusInput> MembershipStatuses { get; init; } = [];

    /// <summary>The Circumstances, ended ones included.</summary>
    public IReadOnlyList<CircumstanceInput> Circumstances { get; init; } = [];

    /// <summary>The Teams.</summary>
    public IReadOnlyList<TeamInput> Teams { get; init; } = [];

    /// <summary>The Connections, whatever their Outcome.</summary>
    public IReadOnlyList<ConnectionInput> Connections { get; init; } = [];

    /// <summary>The Needs.</summary>
    public IReadOnlyList<NeedInput> Needs { get; init; } = [];

    /// <summary>The Standing assignments.</summary>
    public IReadOnlyList<StandingAssignmentInput> StandingAssignments { get; init; } = [];

    /// <summary>The Assignments.</summary>
    public IReadOnlyList<AssignmentInput> Assignments { get; init; } = [];

    /// <summary>The Preferences.</summary>
    public IReadOnlyList<PreferenceInput> Preferences { get; init; } = [];
}
