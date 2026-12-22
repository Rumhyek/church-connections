namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A recordable field built into the application that has its own privacy settings. A Custom field has its privacy
/// row by definition instead. The data model mirrors this enum with a seeded lookup table, and a field privacy row
/// refers to it by foreign key.
/// </summary>
public enum BuiltInField
{
    /// <summary>A Connection's note.</summary>
    Note = 1,

    /// <summary>A Connection's Arrival face and Departure face.</summary>
    Mood = 2,

    /// <summary>A Connection's or Need's Reason.</summary>
    Reason = 3,

    /// <summary>A Person's Circumstances.</summary>
    Circumstance = 4,

    /// <summary>
    /// Reasons and Circumstance types marked Sensitive. Whether a Role, or a Team Coordinator, sees them in full is
    /// recorded on this row.
    /// </summary>
    SensitiveItems = 5,
}
