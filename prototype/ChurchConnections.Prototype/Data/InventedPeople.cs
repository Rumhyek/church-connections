namespace ChurchConnections.Prototype.Data;

// PROTOTYPE: obviously invented Persons and Households for padding a Care list (Settings, "Prototype only").
// Pure functions of the id, so PrototypeData.PersonById and HouseholdById can resolve them anywhere.
// An id is FirstId + team * 10000 + n * 10 + member; the Household id is the same number with member 0.
public static class InventedPeople
{
    public const int FirstId = 100000;

    private static readonly string[] Surnames =
    [
        "Ambervale", "Brackenholt", "Cinderwick", "Dapplemere", "Elderhythe", "Fennimoor", "Gorsebrook", "Hollowmere",
        "Ivelthorpe", "Juniperhaugh", "Kestrelmoor", "Larkwhistle", "Mossgrove", "Nettlecombe", "Oakenfold", "Puddingstone",
        "Quarrendon", "Rushwick", "Saffronby", "Tamblecote", "Umberfield", "Vellacott", "Willowmede", "Yarrowby",
        "Zephyrdale", "Bramblewick", "Copperfen", "Dunmallow", "Foxglover", "Heatherby", "Marigoldson",
    ];

    private static readonly string[] HeadNames =
    [
        "Agatha", "Bertram", "Cordelia", "Desmond", "Edwina", "Florian", "Gwendolyn", "Horace", "Imelda", "Jasper",
        "Leonora", "Montague", "Ottoline", "Percival", "Rosamund", "Septimus", "Theodora", "Ulric", "Verity", "Wilfred",
        "Araminta", "Barnaby", "Clementine", "Ebenezer", "Henrietta", "Ignatius", "Lavinia", "Mortimer", "Philippa",
    ];

    private static readonly string[] PartnerNames =
    [
        "Hector", "Beatrix", "Cuthbert", "Dulcie", "Eustace", "Fenella", "Gideon", "Hermione", "Isadora", "Jolyon",
        "Kezia", "Lysander", "Millicent", "Nicodemus", "Ophelia", "Peregrine", "Quentin", "Rowena", "Sylvester", "Tabitha",
    ];

    private static readonly string[] Streets =
    [
        "Puddle Lane", "Teacup Row", "Lantern Hill", "Thimble Close", "Kettle Green", "Button Walk", "Pennywhistle Way", "Marmalade Court",
    ];

    public static bool Is(int id) => id >= FirstId;

    public static int IdFor(int teamIndex, int n, int member = 0) => FirstId + teamIndex * 10000 + n * 10 + member;

    public static Person PersonFor(int id)
    {
        if (!Is(id)) throw new InvalidOperationException($"No Person with id {id}.");
        var member = id % 10;
        var (teamIndex, n) = Parts(id);
        var surname = Surnames[(n + teamIndex * 11) % Surnames.Length];
        var first = member == 0
            ? HeadNames[(n * 3 + teamIndex * 7) % HeadNames.Length]
            : PartnerNames[(n * 7 + teamIndex * 3) % PartnerNames.Length];
        var age = 34 + (n * 17 + teamIndex * 5) % 58 + member * 2;
        return new Person(id, first, surname, id - member, "Member", age);
    }

    public static Household HouseholdFor(int id)
    {
        if (!Is(id)) throw new InvalidOperationException($"No Household with id {id}.");
        var (teamIndex, n) = Parts(id);
        var head = PersonFor(id - id % 10);
        return new Household(id - id % 10, head.LastName, $"{10 + (n * 13 + teamIndex) % 190} {Streets[(n + teamIndex) % Streets.Length]}");
    }

    private static (int TeamIndex, int N) Parts(int id)
    {
        var offset = id - FirstId;
        return (offset / 10000, offset % 10000 / 10);
    }
}
