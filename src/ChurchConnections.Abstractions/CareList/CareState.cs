namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Whether a Person or Household is up to date with the care a Rule asks for. The state is computed when it is
/// asked for and never stored. It is always drawn as a shape and a word, never by color alone
/// (see <c>StateChip</c> in the Web.Client project).
/// </summary>
public enum CareState
{
    /// <summary>The Rule is met. Drawn as a filled circle.</summary>
    Current = 1,

    /// <summary>The Rule will be broken soon. Drawn as a half-filled circle.</summary>
    DueSoon = 2,

    /// <summary>The Rule is broken. Drawn as an open ring.</summary>
    Overdue = 3,
}
