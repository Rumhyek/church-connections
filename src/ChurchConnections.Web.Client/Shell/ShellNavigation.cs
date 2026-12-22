namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// What the shell knows about the site map: which verb owns an address, which choice it sits under, and the trail
/// that names where it is. Pure functions over an address, so the shell needs no data to draw them.
/// </summary>
public static class ShellNavigation
{
    /// <summary>The words of the trail for an address that is not on the site map.</summary>
    public const string PageNotFoundText = "Page not found";

    private enum StepPlacement
    {
        /// <summary>The page's own steps go after the page.</summary>
        After,

        /// <summary>The page's own steps go between the ancestors and the page, for example a Team between Care list and Households.</summary>
        Before,

        /// <summary>The page's own steps take the place of the page, for example a Person's name instead of "Person".</summary>
        InPlaceOf,
    }

    private sealed record ShellPage(
        string Path,
        string Area,
        ShellVerb Verb,
        string Title,
        IReadOnlyList<TrailStep> Ancestors,
        StepPlacement Placement);

    private static readonly TrailStep CareListAncestor = new("Care list", "/care-list");

    private static readonly IReadOnlyList<ShellPage> Pages =
    [
        new("/", "home", ShellVerb.None, "Home", [], StepPlacement.After),
        new("/care-list", "care-list", ShellVerb.Plan, "Care list", [], StepPlacement.After),
        new("/care-list/households", "care-list", ShellVerb.Plan, "Households", [CareListAncestor], StepPlacement.Before),
        new("/care-sheet", "care-list", ShellVerb.Plan, "Care sheet", [CareListAncestor], StepPlacement.Before),
        new("/timelines", "timelines", ShellVerb.Plan, "Timelines", [], StepPlacement.After),
        new("/insights", "insights", ShellVerb.Plan, "Insights", [], StepPlacement.After),
        new("/people", "people", ShellVerb.LookUp, "People", [], StepPlacement.After),
        new("/log", "log", ShellVerb.Log, "Log a Connection", [], StepPlacement.After),
        new("/settings", "settings", ShellVerb.None, "Settings", [], StepPlacement.After),

        // Pages that are not on the site map but are real addresses, so the trail never calls them "not found".
        new("/sample", "sample", ShellVerb.None, "Shared pictures", [], StepPlacement.After),
        new("/error", "error", ShellVerb.None, "Error", [], StepPlacement.After),
    ];

    private static readonly ShellPage PersonPage =
        new("/people/{id}", "people", ShellVerb.LookUp, "Person", [new TrailStep("People", "/people")], StepPlacement.InPlaceOf);

    /// <summary>
    /// Reduces an address, absolute or relative, to its lower-case path with no query, no fragment and no trailing slash.
    /// </summary>
    /// <param name="address">The address, for example <c>/care-list?team=a</c> or a full URL.</param>
    /// <returns>The path, always starting with a slash.</returns>
    public static string Normalize(string address)
    {
        // Only a web address counts as absolute. On Linux and macOS a rooted path such as "/care-list" also parses as an
        // absolute file URI, which would keep its query string.
        var path = Uri.TryCreate(address, UriKind.Absolute, out var absolute)
                   && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            ? absolute.AbsolutePath
            : address.Split('?', '#')[0];

        return "/" + path.Trim('/').ToLowerInvariant();
    }

    /// <summary>Finds which verb owns an address.</summary>
    /// <param name="address">The address to look up.</param>
    /// <returns>The verb, or <see cref="ShellVerb.None"/> for Home, Settings and unknown addresses.</returns>
    public static ShellVerb VerbFor(string address) => Find(address)?.Verb ?? ShellVerb.None;

    /// <summary>
    /// Finds which large area of the site an address sits under: the Plan choice or Look up page that owns it.
    /// </summary>
    /// <param name="address">The address to look up.</param>
    /// <returns>
    /// <c>home</c>, <c>care-list</c>, <c>timelines</c>, <c>insights</c>, <c>people</c>, <c>log</c> or <c>settings</c>,
    /// or <see langword="null"/> for an unknown address.
    /// </returns>
    public static string? AreaFor(string address) => Find(address)?.Area;

    /// <summary>Builds the trail that names where an address is, in words.</summary>
    /// <param name="address">The address of the current page.</param>
    /// <param name="pageSteps">Steps the page adds, such as a Team's name. Empty for most pages.</param>
    /// <returns>
    /// The steps in order. Every step but the last is a link, except the verb, which opens a panel and has no address.
    /// </returns>
    public static IReadOnlyList<TrailStep> BuildTrail(string address, IReadOnlyList<TrailStep> pageSteps)
    {
        var page = Find(address);
        if (page is null)
        {
            return [new TrailStep(PageNotFoundText, null)];
        }

        var steps = new List<TrailStep>();

        switch (page.Verb)
        {
            case ShellVerb.Plan:
                steps.Add(new TrailStep("Plan", null));
                break;
            case ShellVerb.Log:
                steps.Add(new TrailStep("Log", null));
                break;
            case ShellVerb.LookUp:
                steps.Add(new TrailStep("Look up", null));
                break;
        }

        steps.AddRange(page.Ancestors);

        var self = new TrailStep(page.Title, Normalize(address));
        var hasPageSteps = pageSteps.Count > 0;

        switch (page.Placement)
        {
            case StepPlacement.InPlaceOf when hasPageSteps:
                steps.AddRange(pageSteps);
                break;
            case StepPlacement.Before:
                steps.AddRange(pageSteps);
                steps.Add(self);
                break;
            default:
                steps.Add(self);
                steps.AddRange(pageSteps);
                break;
        }

        return WithLastStepPlain(steps);
    }

    // The last step is where the person is, so it is text and not a link. A step before it keeps the address it was given.
    private static IReadOnlyList<TrailStep> WithLastStepPlain(List<TrailStep> steps)
    {
        steps[^1] = steps[^1] with { Href = null };
        return steps;
    }

    private static ShellPage? Find(string address)
    {
        var path = Normalize(address);

        var exact = Pages.FirstOrDefault(page => page.Path == path);
        if (exact is not null)
        {
            return exact;
        }

        var segments = path.Trim('/').Split('/');
        return segments is ["people", { Length: > 0 }] ? PersonPage : null;
    }
}
