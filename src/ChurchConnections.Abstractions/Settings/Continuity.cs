namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A Rule's choice about who should go. The data model mirrors this enum with a seeded lookup table, and a Rule
/// refers to it by foreign key.
/// </summary>
public enum Continuity
{
    /// <summary>The same Caregiver each time.</summary>
    SameCaregiver = 1,

    /// <summary>Two or three Caregivers taking turns. How large a small set may be is a Fine tuning value.</summary>
    SmallSet = 2,

    /// <summary>Someone different each time.</summary>
    Rotate = 3,

    /// <summary>Anyone on the Team.</summary>
    Any = 4,
}
