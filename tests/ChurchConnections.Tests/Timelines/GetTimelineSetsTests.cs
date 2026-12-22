using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Timelines;

/// <summary>The sets the Timelines page offers, their counts, the key and where the page opens.</summary>
public class GetTimelineSetsTests : TimelinesTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int Eli, int Gwen);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var eli = await church.AddPersonAsync("Eli", "Fairweather");
        var gwen = await church.AddPersonAsync("Gwen", "Hollis");
        await AddCaregiverAsync(church, "Elders", eli);
        await AddCaregiverAsync(church, "Elders", gwen);
        await AddCaregiverAsync(church, "We Care Committee", rue, coordinator: true);
        await AddCircumstanceAsync(church, olga, "Home bound", start: Today.AddDays(-60));
        await AddCircumstanceAsync(church, rue, "Grieving", start: Today.AddDays(-30));
        await AddStandingAsync(church, "Elders", eli, personId: olga);
        await AddStandingAsync(church, "Elders", gwen, personId: rue);
        return new Scene(church, olga, rue, eli, gwen);
    }

    private static Task<TimelineSetList> SetsAsync(IServiceProvider scope) => scope.GetRequiredService<IGetTimelineSetsService>().GetAsync();

    private static IEnumerable<TimelineSetChoice> Every(TimelineSetList sets) =>
        sets.Teams.Concat([sets.Everyone]).Concat(sets.MyHouseholds is { } mine ? [mine] : []).Concat(sets.Caregivers).Concat(sets.Households).Concat(sets.CircumstanceTypes);

    [Fact]
    public async Task Every_count_is_the_number_of_rows_the_same_set_gives()
    {
        var scene = await SceneAsync();
        var linked = await AddLoginAsync(scene.Church, "eli@example.org", personId: scene.Eli);

        foreach (var scope in new[] { As(scene.Church, linked), AsAdmin(scene.Church) })
        {
            var sets = await SetsAsync(scope);

            Assert.NotEmpty(Every(sets));
            foreach (var choice in Every(sets))
            {
                var table = await TableAsync(scope, choice.Set);
                Assert.True(choice.PersonCount == table.Rows.Count, $"{choice.Label} counted {choice.PersonCount} and gave {table.Rows.Count} rows.");
            }
        }
    }

    [Fact]
    public async Task The_chips_are_each_Team_in_its_order_and_Everyone_and_the_lists_are_the_other_Caregivers_Households_and_Circumstance_types()
    {
        var scene = await SceneAsync();
        var linked = await AddLoginAsync(scene.Church, "eli@example.org", personId: scene.Eli);

        var sets = await SetsAsync(As(scene.Church, linked));

        Assert.Equal(["Elders", "We Care Committee", "Pastor"], sets.Teams.Select(t => t.Label));
        Assert.Equal("Everyone", sets.Everyone.Label);
        Assert.Equal(["Gwen Hollis"], sets.Caregivers.Select(c => c.Label));
        Assert.Contains("The Ashdown household", sets.Households.Select(h => h.Label));
        Assert.Contains("Home bound", (await SetsAsync(AsAdmin(scene.Church))).CircumstanceTypes.Select(t => t.Label));
    }

    [Fact]
    public async Task My_Households_is_the_callers_own_Standing_assignments_and_is_absent_for_a_caller_with_none()
    {
        var scene = await SceneAsync();
        var holder = await AddLoginAsync(scene.Church, "eli@example.org", personId: scene.Eli);
        var other = await AddLoginAsync(scene.Church, "olga@example.org", personId: scene.Olga);
        var noPerson = await AddLoginAsync(scene.Church, "nobody@example.org");

        var mine = (await SetsAsync(As(scene.Church, holder))).MyHouseholds;

        Assert.Equal(new TimelineSetChoice(TimelineSet.OfCaregiverStanding(scene.Eli), "My Households", 1), mine);
        Assert.Null((await SetsAsync(As(scene.Church, other))).MyHouseholds);
        Assert.Null((await SetsAsync(As(scene.Church, noPerson))).MyHouseholds);
        Assert.DoesNotContain(scene.Eli, (await SetsAsync(As(scene.Church, holder))).Caregivers.Select(c => c.Set.Id!.Value));
    }

    [Fact]
    public async Task The_page_opens_on_the_first_of_the_callers_own_Teams_else_Everyone_at_the_Timeline_length()
    {
        var scene = await SceneAsync();
        var committee = await scene.Church.TeamIdAsync("We Care Committee");
        var elders = await scene.Church.TeamIdAsync("Elders");
        var coordinator = await AddLoginAsync(scene.Church, "rue@example.org", personId: scene.Rue);
        var caregiver = await AddLoginAsync(scene.Church, "gwen@example.org", personId: scene.Gwen);
        var neither = await AddLoginAsync(scene.Church, "olga@example.org", personId: scene.Olga);
        await using (var context = scene.Church.Context())
        {
            var church = context.Churches.Single(c => c.Id == scene.Church.Id);
            church.TimelineMonths = 18;
            await context.SaveChangesAsync();
        }

        var coordinatorSets = await SetsAsync(As(scene.Church, coordinator));
        var caregiverSets = await SetsAsync(As(scene.Church, caregiver));
        var neitherSets = await SetsAsync(As(scene.Church, neither));

        Assert.Equal(TimelineSet.OfTeam(committee), coordinatorSets.StartingSet);
        Assert.Equal(TimelineSet.OfTeam(elders), caregiverSets.StartingSet);
        Assert.Equal(TimelineSet.Everyone, neitherSets.StartingSet);
        Assert.Equal(18, neitherSets.StartingSpanMonths);
    }

    [Fact]
    public async Task The_key_lists_each_Kind_the_church_has_with_its_picture_and_color()
    {
        var scene = await SceneAsync();
        await AddKindAsync(scene.Church, "Meal", KindPicture.Envelope, KindColor.Rust);

        var sets = await SetsAsync(AsAdmin(scene.Church));

        Assert.Equal(["Visit", "Call", "Card", "Message", "Meal"], sets.Kinds.Select(k => k.Name));
        Assert.Equal(new TimelineKindKey("Meal", KindPicture.Envelope, KindColor.Rust), sets.Kinds[^1]);
        Assert.Equal(new TimelineKindKey("Visit", KindPicture.House, KindColor.Indigo), sets.Kinds[0]);
    }

    [Fact]
    public async Task A_Sensitive_Circumstance_type_is_left_out_of_the_list_for_a_caller_who_may_not_see_it_by_name()
    {
        var scene = await SceneAsync();
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);

        var admin = await SetsAsync(AsAdmin(scene.Church));
        var viewer = await SetsAsync(await AsViewerAsync(scene.Church));

        Assert.Contains("Grieving", admin.CircumstanceTypes.Select(t => t.Label));
        Assert.DoesNotContain("Grieving", viewer.CircumstanceTypes.Select(t => t.Label));
        Assert.Contains("Home bound", viewer.CircumstanceTypes.Select(t => t.Label));
        var griefType = await scene.Church.CircumstanceTypeIdAsync("Grieving");
        var viewerScope = await AsViewerAsync(scene.Church);
        Assert.Null(await viewerScope.GetRequiredService<IGetTimelinesService>().GetAsync(TimelineSet.OfCircumstanceType(griefType), 12));
    }

    [Fact]
    public async Task Mood_may_be_seen_is_true_for_an_Admin_and_a_Coordinator_with_Persons_on_their_Teams_and_false_for_a_plain_Viewer()
    {
        var scene = await SceneAsync();
        var coordinator = await AddLoginAsync(scene.Church, "rue@example.org", personId: scene.Rue);

        Assert.True((await SetsAsync(AsAdmin(scene.Church))).MoodMayBeSeen);
        Assert.True((await SetsAsync(As(scene.Church, coordinator))).MoodMayBeSeen);
        Assert.False((await SetsAsync(await AsViewerAsync(scene.Church))).MoodMayBeSeen);
    }
}
