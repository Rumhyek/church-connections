using ChurchConnections.Prototype.Components.Pages.CareListVariants;
using ChurchConnections.Prototype.Components.Pages.HomeVariants;
using ChurchConnections.Prototype.Components.Pages.HouseholdsVariants;
using ChurchConnections.Prototype.Components.Pages.InsightsVariants;
using ChurchConnections.Prototype.Components.Pages.SettingsVariants;
using ChurchConnections.Prototype.Components.Pages.LogVariants;
using ChurchConnections.Prototype.Components.Pages.MyVisitsVariants;
using ChurchConnections.Prototype.Components.Pages.PeopleVariants;
using ChurchConnections.Prototype.Components.Pages.PersonVariants;
using ChurchConnections.Prototype.Components.Pages.TimelinesVariants;
using ChurchConnections.Prototype.Data;
using Microsoft.AspNetCore.WebUtilities;

namespace ChurchConnections.Prototype.Components.Prototype;

public record PageVariant(string Key, string Name, Type Component);

// Which pages have variants. A page's default is named in defaults, else its first variant.
public static class PageVariants
{
    private static readonly Dictionary<string, string> defaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/"] = "F",
        ["/log"] = "C",
        [PersonSlot] = "F",
        ["/timelines"] = "B",
        ["/insights"] = "B",
        ["/settings"] = "A",
        ["/care-list"] = "C",
        ["/care-list/households"] = "C",
    };

    // The slot for a Care list of a Team where every Rule is "same Caregiver" (Elders, Pastor): the "My visits" screen.
    public const string MyVisitsSlot = "/care-list#my-visits";

    // The slot for any Person page (/people/{id}).
    public const string PersonSlot = "/people#person";

    private static readonly Dictionary<string, IReadOnlyList<PageVariant>> byPath = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/"] =
        [
            new("A", "Next up", typeof(HomeA)),
            new("B", "Team by Team", typeof(HomeB)),
            new("C", "Two hats", typeof(HomeC)),
            new("D", "Numbers are the tabs", typeof(HomeD)),
            new("E", "A tab for each Team", typeof(HomeE)),
            new("F", "Groups, no tabs", typeof(HomeF)),
        ],
        ["/log"] =
        [
            new("A", "The sentence", typeof(LogA)),
            new("B", "One question at a time", typeof(LogB)),
            new("C", "Pictures you tap", typeof(LogC)),
        ],
        ["/people"] =
        [
            new("A", "Households, with chips", typeof(PeopleA)),
            new("B", "The church directory", typeof(PeopleB)),
            new("C", "Start from a question", typeof(PeopleC)),
        ],
        ["/timelines"] =
        [
            new("A", "Quietest first", typeof(TimelinesA)),
            new("B", "A square for each month", typeof(TimelinesB)),
            new("C", "Summary, then groups", typeof(TimelinesC)),
        ],
        ["/settings"] =
        [
            new("A", "A list down the side", typeof(SettingsA)),
            new("B", "What do you want to do?", typeof(SettingsB)),
            new("C", "How the app is set up, written out", typeof(SettingsC)),
        ],
        ["/insights"] =
        [
            new("A", "A report you can read aloud", typeof(InsightsA)),
            new("B", "The whole picture on one screen", typeof(InsightsB)),
            new("C", "Every Rule on one table", typeof(InsightsC)),
        ],
        [PersonSlot] =
        [
            new("A", "Summary, then groups", typeof(PersonA)),
            new("B", "Three tabs", typeof(PersonB)),
            new("C", "Before you go", typeof(PersonC)),
            new("D", "Before you go: cards", typeof(PersonD)),
            new("E", "Before you go: tabs", typeof(PersonE)),
            new("F", "Before you go: groups", typeof(PersonF)),
        ],
        ["/care-list"] =
        [
            new("A", "One list", typeof(CareListA)),
            new("B", "By Caregiver", typeof(CareListB)),
            new("C", "One at a time", typeof(CareListC)),
            new("D", "Gaps you can see", typeof(CareListD)),
        ],
        ["/care-list/households"] =
        [
            new("A", "One table", typeof(HouseholdsA)),
            new("B", "A column per Elder", typeof(HouseholdsB)),
            new("C", "Guided tasks", typeof(HouseholdsC)),
        ],
        [MyVisitsSlot] =
        [
            new("A", "My list, ranked", typeof(MyVisitsA)),
            new("B", "Pace for the year", typeof(MyVisitsB)),
            new("C", "By month due", typeof(MyVisitsC)),
        ],
    };

    // Accepts a path ("/care-list") or a full URI.
    public static IReadOnlyList<PageVariant> For(string path) =>
        byPath.TryGetValue(Slot(path), out var list) ? list : [];

    // The variant slot for a URI: its path, except that a Care list for a "same Caregiver" Team is its own slot.
    public static string Slot(string pathOrUri)
    {
        if (pathOrUri.Contains('#')) return pathOrUri;
        var path = PathOf(pathOrUri);
        if (path.StartsWith("/people/", StringComparison.OrdinalIgnoreCase)) return PersonSlot;
        if (!string.Equals(path, "/care-list", StringComparison.OrdinalIgnoreCase)) return path;
        var query = Uri.TryCreate(pathOrUri, UriKind.Absolute, out var u) ? u.Query : (pathOrUri.Contains('?') ? pathOrUri[pathOrUri.IndexOf('?')..] : "");
        if (!QueryHelpers.ParseQuery(query).TryGetValue("team", out var key) || string.IsNullOrWhiteSpace(key.ToString())) return path;
        var team = PrototypeData.Teams.FirstOrDefault(t => t.Key == key.ToString());
        return team is not null && PrototypeData.IsStandingTeam(team) ? MyVisitsSlot : path;
    }

    public static PageVariant? Default(string path)
    {
        var variants = For(path);
        if (variants.Count == 0) return null;
        return defaults.TryGetValue(Slot(path), out var key) ? variants.FirstOrDefault(v => v.Key == key) ?? variants[0] : variants[0];
    }

    // Whether this URI shows a page with variants. /care-list without ?team= is the Team chooser, which has none.
    public static bool Applies(string uri)
    {
        if (For(uri).Count == 0) return false;
        if (!string.Equals(PathOf(uri), "/care-list", StringComparison.OrdinalIgnoreCase)) return true;
        var query = Uri.TryCreate(uri, UriKind.Absolute, out var u) ? u.Query : (uri.Contains('?') ? uri[uri.IndexOf('?')..] : "");
        return QueryHelpers.ParseQuery(query).TryGetValue("team", out var team) && !string.IsNullOrWhiteSpace(team.ToString());
    }

    public static string PathOf(string pathOrUri)
    {
        var path = Uri.TryCreate(pathOrUri, UriKind.Absolute, out var uri) ? uri.AbsolutePath : pathOrUri.Split('?', '#')[0];
        path = path.TrimEnd('/');
        return path.Length == 0 ? "/" : path;
    }

    // The variant named by ?variant= in the URI, if the route has one by that key (case-insensitive).
    public static PageVariant? InQuery(string uri)
    {
        var query = new Uri(uri).Query;
        if (!QueryHelpers.ParseQuery(query).TryGetValue("variant", out var v)) return null;
        return For(uri).FirstOrDefault(p => string.Equals(p.Key, v.ToString().Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
