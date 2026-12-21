namespace ChurchConnections.Prototype.Components.Shells;

public static class ShellRegistry
{
    public const string Default = "D";

    public static readonly IReadOnlyList<(string Key, string Name, Type Component)> All =
    [
        ("A", "Sidebar and bottom bar", typeof(ShellA)),
        ("B", "Home as hub", typeof(ShellB)),
        ("C", "Teams across the top", typeof(ShellC)),
        ("D", "Three verbs", typeof(ShellD)),
    ];

    // Case-insensitive lookup; null when the key is missing or unknown.
    public static string? Normalize(string? key) =>
        All.Select(s => s.Key).FirstOrDefault(k => string.Equals(k, key?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static int IndexOf(string key) => All.ToList().FindIndex(s => s.Key == key);

    public static (string Key, string Name, Type Component) Get(string key) => All[Math.Max(0, IndexOf(key))];
}
