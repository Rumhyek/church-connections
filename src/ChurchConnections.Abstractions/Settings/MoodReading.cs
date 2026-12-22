namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The Mood recorded for a Connection, as a read Service hands it to a page. It is absent altogether (a
/// <see langword="null"/> where this record would be) for anyone not allowed to see Mood, so nothing shows that Mood was
/// recorded.
/// </summary>
/// <param name="ArrivalFace">The face (1 to 5) at the start, or <see langword="null"/>.</param>
/// <param name="DepartureFace">The face (1 to 5) at the end, or <see langword="null"/>.</param>
/// <param name="EnteredByCaregiver">Whether the Caregiver entered it personally.</param>
public sealed record MoodReading(int? ArrivalFace, int? DepartureFace, bool EnteredByCaregiver);
