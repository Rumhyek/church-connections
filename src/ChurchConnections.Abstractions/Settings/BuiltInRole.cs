namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The Roles every church starts with. A custom Role is any Role that names none of these. The data model mirrors
/// this enum with a seeded lookup table, and a Role refers to it by foreign key when it is built in.
/// </summary>
public enum BuiltInRole
{
    /// <summary>Does everything, including Settings.</summary>
    Admin = 1,

    /// <summary>Reads Care lists and Timelines.</summary>
    Viewer = 2,
}
