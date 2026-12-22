namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// Whether a Rule targets Persons or Households. The data model mirrors this enum with a seeded lookup table, and a
/// Rule refers to it by foreign key.
/// </summary>
public enum Unit
{
    /// <summary>The Rule targets each Person it covers.</summary>
    Person = 1,

    /// <summary>The Rule targets each Household it covers.</summary>
    Household = 2,
}
