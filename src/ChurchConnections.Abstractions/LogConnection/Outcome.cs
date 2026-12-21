namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>
/// What came of a Connection. A Timeline mark is drawn filled for <see cref="Completed"/>, hollow for
/// <see cref="Attempted"/> and hollow with a slash for <see cref="Declined"/>. Only a completed Connection counts
/// towards a Rule.
/// </summary>
public enum Outcome
{
    /// <summary>The Caregiver reached the Visitee. Drawn filled.</summary>
    Completed = 1,

    /// <summary>The Caregiver tried and did not reach the Visitee. Drawn hollow.</summary>
    Attempted = 2,

    /// <summary>The Visitee declined the Connection. Drawn hollow with a slash.</summary>
    Declined = 3,
}
