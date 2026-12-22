namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>A new Connection to record. Whether Mood and Note are kept, who the Mood is credited to and the Team are decided in Domain.</summary>
/// <param name="VisiteeIds">The Persons visited, all of one Household. At least one.</param>
/// <param name="CaregiverId">The Caregiver who made it.</param>
/// <param name="Date">The day it happened. Not in the future.</param>
/// <param name="KindId">The Kind.</param>
/// <param name="ReasonId">The Reason.</param>
/// <param name="Outcome">What came of it.</param>
/// <param name="ArrivalFace">The face (1 to 5) on arrival, or <see langword="null"/>.</param>
/// <param name="DepartureFace">The face (1 to 5) on leaving, or <see langword="null"/>.</param>
/// <param name="Note">The Note, or <see langword="null"/>. Dropped while Notes are off.</param>
/// <param name="RuleId">The Rule of the Care list row it was logged from, or <see langword="null"/>. Domain takes the Team from it.</param>
/// <param name="NeedId">The Need it was logged from, or <see langword="null"/>. Domain takes the Team from it, and a completed Connection closes it.</param>
/// <param name="TeamId">The Team, used only when there is neither a Rule nor a Need; otherwise ignored.</param>
public sealed record LogConnectionRequest(
    IReadOnlyList<int> VisiteeIds,
    int CaregiverId,
    DateOnly Date,
    int KindId,
    int ReasonId,
    Outcome Outcome,
    int? ArrivalFace,
    int? DepartureFace,
    string? Note,
    int? RuleId,
    int? NeedId,
    int? TeamId);

/// <summary>
/// A saved Connection with its answers replaced. The Rule or Need it was logged from, and so its Team when it was logged
/// from one, cannot be changed.
/// </summary>
/// <param name="ConnectionId">The Connection.</param>
/// <param name="VisiteeIds">The Persons visited, all of one Household. At least one.</param>
/// <param name="CaregiverId">The Caregiver who made it.</param>
/// <param name="Date">The day it happened. Not in the future.</param>
/// <param name="KindId">The Kind.</param>
/// <param name="ReasonId">The Reason.</param>
/// <param name="Outcome">What came of it.</param>
/// <param name="ArrivalFace">The face (1 to 5) on arrival, or <see langword="null"/>.</param>
/// <param name="DepartureFace">The face (1 to 5) on leaving, or <see langword="null"/>.</param>
/// <param name="Note">The Note, or <see langword="null"/>. Dropped while Notes are off.</param>
/// <param name="TeamId">The Team, used only for a Connection that was logged from neither a Rule nor a Need; otherwise ignored.</param>
public sealed record ChangeConnectionRequest(
    int ConnectionId,
    IReadOnlyList<int> VisiteeIds,
    int CaregiverId,
    DateOnly Date,
    int KindId,
    int ReasonId,
    Outcome Outcome,
    int? ArrivalFace,
    int? DepartureFace,
    string? Note,
    int? TeamId);

/// <summary>What a Team's list shows done because of a Connection.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
public sealed record SatisfiedTeam(int TeamId, string TeamName);

/// <summary>What saving or changing a Connection did, for the confirmation.</summary>
/// <param name="ConnectionId">The saved Connection.</param>
/// <param name="TeamId">The Team it was made for.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="TeamsNowShowingDone">The Teams that have a Rule this Connection counts toward and whose row for the Visitee is now Current.</param>
/// <param name="ClosedNeedId">The Need this Connection closed, or <see langword="null"/>.</param>
/// <param name="ReopenedNeedId">The Need this change reopened, or <see langword="null"/>. Always <see langword="null"/> when logging.</param>
public sealed record SavedConnection(
    int ConnectionId,
    int TeamId,
    string TeamName,
    IReadOnlyList<SatisfiedTeam> TeamsNowShowingDone,
    int? ClosedNeedId,
    int? ReopenedNeedId);

/// <summary>What removing a Connection did.</summary>
/// <param name="ReopenedNeedId">The Need that is open again because the Connection that closed it is gone, or <see langword="null"/>.</param>
public sealed record RemovedConnection(int? ReopenedNeedId);
