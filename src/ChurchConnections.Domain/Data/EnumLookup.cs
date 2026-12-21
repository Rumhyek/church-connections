namespace ChurchConnections.Domain.Data;

/// <summary>
/// One row of the lookup table that mirrors an enum: the identifier equal to the enum's number, and its name. These
/// tables have no church ID, are seeded by migration and are never edited at run time. Every column that stores the
/// enum has a foreign key to its table, so the database refuses a value the code does not define.
/// </summary>
/// <typeparam name="TEnum">The enum this table mirrors. Each one is registered in <see cref="LookupEnums"/>.</typeparam>
public class EnumLookup<TEnum>
    where TEnum : struct, Enum
{
    /// <summary>The enum value, stored as its number.</summary>
    public TEnum Id { get; set; }

    /// <summary>The name of the enum value.</summary>
    public required string Name { get; set; }
}
