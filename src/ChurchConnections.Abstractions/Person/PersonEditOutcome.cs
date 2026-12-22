namespace ChurchConnections.Abstractions.Person;

/// <summary>
/// How a change made from the Person page ended. A caller who may not make the change is refused with a
/// <see cref="Settings.NotPermittedException"/> instead, so these are only the outcomes for a caller who may.
/// </summary>
public enum PersonEditOutcome
{
    /// <summary>The change was made.</summary>
    Done = 1,

    /// <summary>The Person, Circumstance, Need, Team, Reason or Membership status does not exist in this church, or the Need is no longer open.</summary>
    NotFound = 2,

    /// <summary>The Person already has a Circumstance of that type.</summary>
    AlreadyHeld = 3,

    /// <summary>The Circumstance is not temporary, so it has no review date to extend.</summary>
    NotTemporary = 4,

    /// <summary>Something required is missing: a Need needs its text, a Team and a Reason.</summary>
    Incomplete = 5,

    /// <summary>The named Preference Caregiver is not a Caregiver on any Team, or is the Person themselves.</summary>
    NotACaregiver = 6,
}
