using ChurchConnections.Abstractions.LogConnection;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// The answers of a Connection that saving and changing share, taken from a <see cref="LogConnectionRequest"/> or a
/// <see cref="ChangeConnectionRequest"/>. What belongs to only one of them (the Rule, the Need, the Team) is not here.
/// </summary>
/// <param name="VisiteeIds">The Persons visited.</param>
/// <param name="CaregiverId">The Caregiver.</param>
/// <param name="Date">The day it happened.</param>
/// <param name="KindId">The Kind.</param>
/// <param name="ReasonId">The Reason.</param>
/// <param name="Outcome">What came of it.</param>
/// <param name="ArrivalFace">The face on arrival, as sent.</param>
/// <param name="DepartureFace">The face on leaving, as sent.</param>
/// <param name="Note">The Note, as sent.</param>
public sealed record ConnectionDetails(
    IReadOnlyList<int> VisiteeIds,
    int CaregiverId,
    DateOnly Date,
    int KindId,
    int ReasonId,
    Outcome Outcome,
    int? ArrivalFace,
    int? DepartureFace,
    string? Note)
{
    /// <summary>Takes the shared answers of a new Connection.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The answers.</returns>
    public static ConnectionDetails From(LogConnectionRequest request) => new(
        request.VisiteeIds, request.CaregiverId, request.Date, request.KindId, request.ReasonId, request.Outcome,
        request.ArrivalFace, request.DepartureFace, request.Note);

    /// <summary>Takes the shared answers of a change.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The answers.</returns>
    public static ConnectionDetails From(ChangeConnectionRequest request) => new(
        request.VisiteeIds, request.CaregiverId, request.Date, request.KindId, request.ReasonId, request.Outcome,
        request.ArrivalFace, request.DepartureFace, request.Note);
}
