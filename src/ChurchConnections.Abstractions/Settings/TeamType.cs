namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// How a Team works, chosen by an Admin on the Team and never derived from its Rules. The data model mirrors this
/// enum with a seeded lookup table, and a Team refers to it by foreign key.
/// </summary>
public enum TeamType
{
    /// <summary>The Team decides who goes each time and plans from the Care list.</summary>
    Committee = 1,

    /// <summary>Each Caregiver keeps their own Households and works from My visits.</summary>
    Standing = 2,
}
