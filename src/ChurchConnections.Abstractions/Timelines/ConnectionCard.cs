using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Timelines;

/// <summary>One Visitee of a Connection, named.</summary>
/// <param name="PersonId">The Person.</param>
/// <param name="FullName">The Person's name.</param>
public sealed record ConnectionCardVisitee(int PersonId, string FullName);

/// <summary>A Mood face and the Anchor word the church gave it.</summary>
/// <param name="Face">The face, 1 to 5.</param>
/// <param name="Anchor">The Anchor word for that face.</param>
public sealed record ConnectionCardFace(int Face, string Anchor);

/// <summary>
/// One Connection in full, filtered for the caller: what the Connection detail view shows under a Timeline's selected
/// mark, on the Timelines page and on the Person page.
/// </summary>
/// <param name="ConnectionId">The Connection.</param>
/// <param name="Date">The day it happened.</param>
/// <param name="KindName">The Kind's name.</param>
/// <param name="KindPicture">The Kind's picture.</param>
/// <param name="KindColor">The Kind's color.</param>
/// <param name="Outcome">What came of it.</param>
/// <param name="Visitees">The Persons who received it.</param>
/// <param name="CaregiverName">The Caregiver.</param>
/// <param name="TeamName">The Team the Connection was made for, as recorded on it.</param>
/// <param name="Reason">The Reason, the neutral label for a Sensitive one the caller may not see, or <see langword="null"/> when the caller may not see Reasons.</param>
/// <param name="Arrival">The face at the start with its Anchor, or <see langword="null"/> when not recorded or not visible.</param>
/// <param name="Departure">The face at the end with its Anchor, or <see langword="null"/> when not recorded or not visible.</param>
/// <param name="MoodSecondhand">Whether a Coordinator entered the Mood from a report, not the Caregiver. False when there is no Mood to show.</param>
/// <param name="Note">The note, or <see langword="null"/> unless Notes are on and the caller may see it.</param>
/// <param name="MayCorrect">Whether the caller may change or remove it: its own Caregiver, the Coordinator of the Team recorded on it, or an Admin.</param>
public sealed record ConnectionCard(
    int ConnectionId,
    DateOnly Date,
    string KindName,
    KindPicture KindPicture,
    KindColor KindColor,
    Outcome Outcome,
    IReadOnlyList<ConnectionCardVisitee> Visitees,
    string CaregiverName,
    string TeamName,
    LabelledItem? Reason,
    ConnectionCardFace? Arrival,
    ConnectionCardFace? Departure,
    bool MoodSecondhand,
    string? Note,
    bool MayCorrect);
