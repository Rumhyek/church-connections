using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// What a Role may hold and how it is put in words, in one place. The sentence in the Roles table is composed only here.
/// </summary>
internal static class RoleDefinitions
{
    /// <summary>
    /// What a custom Role may be given, in the order the permissions are listed. <see cref="Permission.ChangeSettings"/>
    /// is absent on purpose: Settings stays with the built-in Admin Role (ADR 0010).
    /// </summary>
    public static IReadOnlyList<Permission> Grantable { get; } = [Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights];

    /// <summary>Puts a Role's permissions in one plain sentence: "See Care lists and see Timelines."</summary>
    /// <param name="permissions">The permissions held, in any order.</param>
    /// <returns>The sentence, with the permissions in the order <see cref="Permission"/> lists them.</returns>
    public static string Sentence(IEnumerable<Permission> permissions)
    {
        var phrases = permissions.Distinct().OrderBy(p => (int)p).Select(Phrase).ToList();
        if (phrases.Count == 0)
        {
            return "Nothing yet.";
        }

        var joined = phrases.Count == 1
            ? phrases[0]
            : string.Join(", ", phrases.Take(phrases.Count - 1)) + " and " + phrases[^1];
        return char.ToUpperInvariant(joined[0]) + joined[1..] + ".";
    }

    private static string Phrase(Permission permission) => permission switch
    {
        Permission.SeeCareLists => "see Care lists",
        Permission.SeeTimelines => "see Timelines",
        Permission.SeeInsights => "see Insights",
        Permission.ChangeSettings => "change Settings",
        _ => throw new ArgumentOutOfRangeException(nameof(permission), permission, null),
    };
}
