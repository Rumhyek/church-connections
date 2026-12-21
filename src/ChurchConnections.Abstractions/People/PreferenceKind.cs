namespace ChurchConnections.Abstractions.People;

/// <summary>
/// A Person's stated wish about who visits them. The data model mirrors this enum with a seeded lookup table, and a
/// Preference refers to it by foreign key.
/// </summary>
public enum PreferenceKind
{
    /// <summary>The Person wants someone they already know.</summary>
    FamiliarCaregiver = 1,

    /// <summary>The Person wants different people each time.</summary>
    DifferentPeople = 2,

    /// <summary>The Person wants one named Caregiver.</summary>
    NamedCaregiver = 3,
}
