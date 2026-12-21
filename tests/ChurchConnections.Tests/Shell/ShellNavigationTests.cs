using ChurchConnections.Web.Client.Shell;

namespace ChurchConnections.Tests.Shell;

public class ShellNavigationTests
{
    [Theory]
    [InlineData("/", ShellVerb.None)]
    [InlineData("/settings", ShellVerb.None)]
    [InlineData("/care-list", ShellVerb.Plan)]
    [InlineData("/care-list/households", ShellVerb.Plan)]
    [InlineData("/care-sheet", ShellVerb.Plan)]
    [InlineData("/timelines", ShellVerb.Plan)]
    [InlineData("/insights", ShellVerb.Plan)]
    [InlineData("/people", ShellVerb.LookUp)]
    [InlineData("/people/42", ShellVerb.LookUp)]
    [InlineData("/log", ShellVerb.Log)]
    [InlineData("/nowhere", ShellVerb.None)]
    public void Each_address_belongs_to_one_verb(string path, ShellVerb expected)
    {
        Assert.Equal(expected, ShellNavigation.VerbFor(path));
    }

    [Theory]
    [InlineData("/care-list?team=elders", "/care-list")]
    [InlineData("https://example.test/care-list/?team=a#top", "/care-list")]
    [InlineData("/Care-List/Households/", "/care-list/households")]
    [InlineData("", "/")]
    public void Addresses_are_compared_without_query_case_or_trailing_slash(string input, string expected)
    {
        Assert.Equal(expected, ShellNavigation.Normalize(input));
    }

    [Theory]
    [InlineData("/care-list/households", "care-list")]
    [InlineData("/care-sheet", "care-list")]
    [InlineData("/people/7", "people")]
    [InlineData("/", "home")]
    public void Pages_under_a_choice_report_that_choice_as_their_area(string path, string area)
    {
        Assert.Equal(area, ShellNavigation.AreaFor(path));
    }

    [Fact]
    public void Unknown_address_has_no_area()
    {
        Assert.Null(ShellNavigation.AreaFor("/nowhere"));
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/settings", "Settings")]
    [InlineData("/care-list", "Plan > Care list")]
    [InlineData("/timelines", "Plan > Timelines")]
    [InlineData("/insights", "Plan > Insights")]
    [InlineData("/care-list/households", "Plan > Care list > Households")]
    [InlineData("/care-sheet", "Plan > Care list > Care sheet")]
    [InlineData("/people", "Look up > People")]
    [InlineData("/people/9", "Look up > People > Person")]
    [InlineData("/log", "Log > Log a Connection")]
    [InlineData("/sample", "Shared pictures")]
    [InlineData("/error", "Error")]
    [InlineData("/nowhere", "Page not found")]
    [InlineData("/not-found", "Page not found")]
    public void Trail_names_the_verb_then_the_page(string path, string expected)
    {
        Assert.Equal(expected, Words(ShellNavigation.BuildTrail(path, [])));
    }

    [Fact]
    public void Every_step_but_the_last_is_a_link_except_the_verb()
    {
        var trail = ShellNavigation.BuildTrail("/people/9", []);

        Assert.Null(trail[0].Href); // A verb opens a panel and has no address of its own.
        Assert.Equal("/people", trail[1].Href);
        Assert.Null(trail[^1].Href);
    }

    [Fact]
    public void A_step_a_page_adds_goes_after_the_page_and_makes_it_a_link()
    {
        var trail = ShellNavigation.BuildTrail("/care-list", [new TrailStep("Evergreen Team", null)]);

        Assert.Equal("Plan > Care list > Evergreen Team", Words(trail));
        Assert.Equal("/care-list", trail[1].Href);
        Assert.Null(trail[2].Href);
    }

    [Fact]
    public void Care_list_in_the_trail_leads_back_to_the_list_of_Teams()
    {
        var trail = ShellNavigation.BuildTrail("/care-list/households", [new TrailStep("Evergreen Team", "/care-list?team=evergreen")]);

        Assert.Equal("Plan > Care list > Evergreen Team > Households", Words(trail));
        Assert.Equal("/care-list", trail[1].Href);
        Assert.Equal("/care-list?team=evergreen", trail[2].Href);
        Assert.Null(trail[3].Href);
    }

    [Fact]
    public void A_Persons_name_replaces_the_word_Person()
    {
        var trail = ShellNavigation.BuildTrail("/people/9", [new TrailStep("Sample Person", null)]);

        Assert.Equal("Look up > People > Sample Person", Words(trail));
    }

    private static string Words(IEnumerable<TrailStep> trail) => string.Join(" > ", trail.Select(step => step.Text));
}
