namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A thing a Role may be given. The data model mirrors this enum with a seeded lookup table, and a Role permission
/// row refers to it by foreign key. The sign-in issue owns what each value allows; the data model only stores them.
/// </summary>
public enum Permission
{
    /// <summary>Open Care lists.</summary>
    SeeCareLists = 1,

    /// <summary>Open Timelines.</summary>
    SeeTimelines = 2,

    /// <summary>Open Insights.</summary>
    SeeInsights = 3,

    /// <summary>Change Settings. Held only by the built-in Admin Role.</summary>
    ChangeSettings = 4,
}
