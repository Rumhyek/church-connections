namespace ChurchConnections.Abstractions.Import;

/// <summary>
/// A standard field of a Person or Household that an Import column can map to. A column that maps to none of these
/// becomes a Custom field instead. The data model mirrors this enum with a seeded lookup table, and an Import column
/// mapping refers to it by foreign key.
/// </summary>
/// <remarks>
/// No real export has been examined yet, so the Import issue may add values here, with a migration.
/// </remarks>
public enum StandardImportField
{
    /// <summary>The Source system's own identifier for the Person.</summary>
    SourcePersonId = 1,

    /// <summary>The Person's first name.</summary>
    FirstName = 2,

    /// <summary>The Person's last name.</summary>
    LastName = 3,

    /// <summary>The Person's phone number.</summary>
    Phone = 4,

    /// <summary>The Person's email address.</summary>
    Email = 5,

    /// <summary>The Source system's key for the Household, if it has one.</summary>
    HouseholdKey = 6,

    /// <summary>The Household's name.</summary>
    HouseholdName = 7,

    /// <summary>The Household's address.</summary>
    Address = 8,

    /// <summary>The Person's Membership status, as the Source system names it.</summary>
    MembershipStatus = 9,

    /// <summary>The Person's date of birth, as a year-month-day date or a month/day/year one.</summary>
    BirthDate = 10,
}
