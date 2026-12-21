using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// The one list of enums that are stored in the database, each with a seeded lookup table (ADR 0009). Adding an enum
/// to the database means adding it here; a test fails for any enum in Abstractions that is in neither this list nor
/// the test's list of enums that are never stored.
/// </summary>
/// <remarks>
/// Each table is an <see cref="EnumLookup{TEnum}"/>. The tables are seeded by migration, so adding or renaming an
/// enum value needs a migration.
/// </remarks>
public static class LookupEnums
{
    private static readonly List<(Type Enum, string Table)> Registered = [];
    private static readonly List<Action<ModelBuilder>> Configurers = [];

    /// <summary>Every enum stored in the database, paired with the name of its lookup table.</summary>
    public static IReadOnlyList<(Type Enum, string Table)> All { get; } = Registered;

    static LookupEnums()
    {
        Register<Outcome>();
        Register<Continuity>();
        Register<Unit>();
        Register<TeamType>();
        Register<PreferenceKind>();
        Register<KindPicture>();
        Register<KindColor>();
        Register<CustomFieldDataType>();
        Register<BuiltInField>();
        Register<BuiltInRole>();
        Register<Permission>();
        Register<AuditAction>();
        Register<ImportFlagReason>();
        Register<StandardImportField>();
    }

    private static void Register<TEnum>()
        where TEnum : struct, Enum
    {
        Registered.Add((typeof(TEnum), typeof(TEnum).Name + "Lookup"));
        Configurers.Add(Configure<TEnum>);
    }

    /// <summary>Maps and seeds every lookup table. Called once from the context's model building.</summary>
    /// <param name="modelBuilder">The model being built.</param>
    internal static void Configure(ModelBuilder modelBuilder)
    {
        foreach (var configure in Configurers)
        {
            configure(modelBuilder);
        }
    }

    private static void Configure<TEnum>(ModelBuilder modelBuilder)
        where TEnum : struct, Enum
    {
        var table = typeof(TEnum).Name + "Lookup";
        modelBuilder.Entity<EnumLookup<TEnum>>(lookup =>
        {
            lookup.ToTable(table);
            lookup.HasKey(row => row.Id);
            lookup.Property(row => row.Id).ValueGeneratedNever();
            lookup.Property(row => row.Name).HasMaxLength(100);
            lookup.HasData(Enum.GetValues<TEnum>().Select(value => new EnumLookup<TEnum> { Id = value, Name = value.ToString() }));
        });
    }
}
