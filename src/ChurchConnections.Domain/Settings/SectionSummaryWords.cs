namespace ChurchConnections.Domain.Settings;

/// <summary>The small words the section list's summary lines are made of.</summary>
internal static class SectionSummaryWords
{
    /// <summary>"1 Team" or "3 Teams".</summary>
    public static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

    /// <summary>"Visit", "Visit and Call" or "Visit, Call and Card".</summary>
    public static string JoinAnd(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}",
    };
}
