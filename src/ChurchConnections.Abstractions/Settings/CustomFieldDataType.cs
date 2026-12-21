namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The kind of value a Custom field holds. The data model mirrors this enum with a seeded lookup table, and a Custom
/// field definition refers to it by foreign key.
/// </summary>
public enum CustomFieldDataType
{
    /// <summary>Free text.</summary>
    Text = 1,

    /// <summary>A number.</summary>
    Number = 2,

    /// <summary>A calendar date.</summary>
    Date = 3,

    /// <summary>Yes or no.</summary>
    YesOrNo = 4,
}
