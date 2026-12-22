namespace ChurchConnections.Domain.Development;

/// <summary>The fixed lists the invented dataset draws names from. Surnames are made by joining two invented halves, so none is a real family's.</summary>
internal static class InventedNames
{
    private static readonly string[] SurnameStarts = ["Alder", "Bram", "Cob", "Dun", "Elm", "Fern", "Gorse", "Hazel"];
    private static readonly string[] SurnameEnds = ["wick", "ford", "bury", "stead", "combe", "hurst", "mere", "thorpe"];

    private static readonly string[] AdultFirstNames =
    [
        "Alma", "Bram", "Cora", "Dov", "Edda", "Finn", "Greta", "Hugo", "Iris", "Jory", "Kira", "Lars", "Mabel", "Nils",
        "Odette", "Pim", "Quin", "Rhea", "Soren", "Tilda", "Ulf", "Vera", "Wren", "Xan", "Yara", "Zeb", "Anselm", "Bryn",
        "Calla", "Dara", "Elio", "Fenna", "Gil", "Hana", "Ivo", "Juno", "Kell", "Lyra", "Milo", "Nora",
    ];

    private static readonly string[] ChildFirstNames =
    [
        "Pip", "Tamsin", "Rook", "Bea", "Cass", "Dill", "Edie", "Fox", "Gus", "Hettie", "Indy", "Jem", "Kit", "Lark", "Moss", "Nell",
    ];

    private static readonly string[] Streets =
    [
        "Larch Row", "Ferncliff Avenue", "Millpond Lane", "Copperbeech Road", "Orchard Hill", "Wrenfield Court", "Saltmarsh Drive", "Tansy Street",
    ];

    /// <summary>The surname of the Household with the given number, from 1 to 64, all different.</summary>
    public static string Surname(int household) =>
        SurnameStarts[(household - 1) / SurnameEnds.Length % SurnameStarts.Length] + SurnameEnds[(household - 1) % SurnameEnds.Length];

    /// <summary>An adult first name, the same for the same index.</summary>
    public static string Adult(int index) => AdultFirstNames[index % AdultFirstNames.Length];

    /// <summary>A child first name, the same for the same index.</summary>
    public static string Child(int index) => ChildFirstNames[index % ChildFirstNames.Length];

    /// <summary>A street address that does not exist.</summary>
    public static string Address(int household) => $"{10 + household * 3} {Streets[household % Streets.Length]}";
}
