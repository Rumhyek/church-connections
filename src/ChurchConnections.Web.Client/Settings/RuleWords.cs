namespace ChurchConnections.Web.Client.Settings;

/// <summary>The small words a Settings page uses to put a list of names into a sentence.</summary>
public static class RuleWords
{
    /// <summary>Joins names with "and": "A", "A and B", "A, B and C".</summary>
    /// <param name="names">The names.</param>
    /// <returns>The joined text. Empty for no names.</returns>
    public static string JoinAnd(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        2 => $"{names[0]} and {names[1]}",
        _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
    };

    /// <summary>Says how many of a thing: "1 Person", "3 Persons".</summary>
    /// <param name="count">How many.</param>
    /// <param name="one">The singular.</param>
    /// <param name="many">The plural.</param>
    /// <returns>The count and the word.</returns>
    public static string Count(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";
}
