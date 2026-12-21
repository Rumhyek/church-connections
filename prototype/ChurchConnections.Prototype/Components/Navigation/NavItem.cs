namespace ChurchConnections.Prototype.Components.Navigation;

public record NavItem(string Key, string Label, string Href, string Icon, bool PhoneFirst, bool AdminOnly);

public static class NavItems
{
    // Site-map order. Person has no entry: it is reached from People.
    public static readonly IReadOnlyList<NavItem> All =
    [
        new("home", "Home", "/", "home", PhoneFirst: true, AdminOnly: false),
        new("care-list", "Care list", "/care-list", "list", PhoneFirst: false, AdminOnly: false),
        new("people", "People", "/people", "people", PhoneFirst: true, AdminOnly: false),
        new("log", "Log a Connection", "/log", "plus", PhoneFirst: true, AdminOnly: false),
        new("timelines", "Timelines", "/timelines", "timeline", PhoneFirst: false, AdminOnly: false),
        new("insights", "Insights", "/insights", "insights", PhoneFirst: false, AdminOnly: true),
        new("settings", "Settings", "/settings", "settings", PhoneFirst: false, AdminOnly: true),
    ];

    // True when currentUri (absolute or relative, with or without a query) is inside the item's area.
    public static bool IsActive(NavItem item, string currentUri)
    {
        var path = Uri.TryCreate(currentUri, UriKind.Absolute, out var abs) ? abs.AbsolutePath : currentUri.Split('?', '#')[0];
        path = "/" + path.Trim('/');
        if (item.Href == "/") return path == "/";
        return path.Equals(item.Href, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(item.Href + "/", StringComparison.OrdinalIgnoreCase);
    }
}
