namespace ChurchConnections.Abstractions.Import;

/// <summary>
/// Why an Import flagged a Person for a leader. The data model mirrors this enum with a seeded lookup table, and an
/// Import flag refers to it by foreign key.
/// </summary>
public enum ImportFlagReason
{
    /// <summary>The Person was in an earlier export and is missing from this one.</summary>
    NoLongerInSourceSystem = 1,

    /// <summary>Something about the Person changed in the Source system.</summary>
    ChangedInSourceSystem = 2,
}
