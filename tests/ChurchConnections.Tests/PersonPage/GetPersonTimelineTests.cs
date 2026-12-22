using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>One Person's Timeline: every Team's Connections over the Timeline length, with Mood and Sensitive Circumstances behind privacy.</summary>
public class GetPersonTimelineTests : PersonPageTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Rue, int Quin, int QuinLogin);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        await AddCaregiverAsync(church, "Elders", rue);
        await AddCaregiverAsync(church, "We Care Committee", quin, coordinator: true);
        await AddCircumstanceAsync(church, olga, "Home bound", start: Today.AddDays(-60));
        return new Scene(church, olga, rue, quin, await AddLoginAsync(church, "quin@example.org", personId: quin));
    }

    private static Task<PersonTimeline?> TimelineAsync(IServiceProvider scope, int personId) =>
        scope.GetRequiredService<IGetPersonTimelineService>().GetAsync(personId);

    [Fact]
    public async Task The_Timeline_has_every_Connection_with_the_Person_from_any_Team_whatever_its_Outcome_over_the_Timeline_length()
    {
        var scene = await SceneAsync();
        var elders = await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddDays(-40), [scene.Olga], reason: "Elder visit");
        var weCare = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-10), [scene.Olga], outcome: Outcome.Attempted);
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddMonths(-13), [scene.Olga]);
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-5), [scene.Rue]);
        var removed = await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-3), [scene.Olga]);
        await using (var context = scene.Church.Context())
        {
            (await context.Connections.SingleAsync(c => c.Id == removed)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var timeline = (await TimelineAsync(AsAdmin(scene.Church), scene.Olga))!;

        Assert.Equal((Today.AddMonths(-12), Today, 12), (timeline.From, timeline.To, timeline.Months));
        Assert.Equal([elders, weCare], timeline.Marks.Select(m => m.ConnectionId));
        Assert.Equal(Outcome.Attempted, timeline.Marks[1].Outcome);
        Assert.Equal(("Visit", "Rue Dunmere"), (timeline.Marks[0].KindName, timeline.Marks[0].CaregiverName));
    }

    [Fact]
    public async Task The_Timeline_length_setting_decides_how_far_back_it_reaches()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", Today.AddMonths(-8), [scene.Olga], reason: "Elder visit");
        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).TimelineMonths = 6;
            await context.SaveChangesAsync();
        }

        var timeline = (await TimelineAsync(AsAdmin(scene.Church), scene.Olga))!;

        Assert.Equal(6, timeline.Months);
        Assert.Equal(Today.AddMonths(-6), timeline.From);
        Assert.Empty(timeline.Marks);
    }

    [Fact]
    public async Task Whether_Mood_is_recorded_is_reported_only_to_a_caller_who_may_see_Mood_for_this_Person()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-10), [scene.Olga], arrival: 2, departure: 4);
        await AddConnectionAsync(scene.Church, scene.Quin, "We Care Committee", Today.AddDays(-9), [scene.Olga]);

        var admin = (await TimelineAsync(AsAdmin(scene.Church), scene.Olga))!;
        var coordinator = (await TimelineAsync(As(scene.Church, scene.QuinLogin), scene.Olga))!;
        var viewer = (await TimelineAsync(await AsViewerAsync(scene.Church), scene.Olga))!;
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Mood);
        var opened = (await TimelineAsync(await AsViewerAsync(scene.Church), scene.Olga))!;

        Assert.Equal([true, false], admin.Marks.Select(m => m.MoodRecorded));
        Assert.Equal([true, false], coordinator.Marks.Select(m => m.MoodRecorded));
        Assert.Equal([false, false], viewer.Marks.Select(m => m.MoodRecorded));
        Assert.Equal([true, false], opened.Marks.Select(m => m.MoodRecorded));
    }

    [Fact]
    public async Task A_Circumstance_added_and_ended_the_same_day_leaves_no_band_on_the_Person_or_in_the_Timelines_table()
    {
        var scene = await SceneAsync();
        var typeId = await scene.Church.CircumstanceTypeIdAsync("In hospital");
        var added = await AsAdmin(scene.Church).GetRequiredService<IAddCircumstanceService>().AddAsync(scene.Olga, typeId);
        await using (var context = scene.Church.Context())
        {
            var circumstance = await context.Circumstances.SingleAsync(c => c.CircumstanceTypeId == typeId);
            await AsAdmin(scene.Church).GetRequiredService<IEndCircumstanceService>().EndAsync(circumstance.Id);
        }

        var timeline = (await TimelineAsync(AsAdmin(scene.Church), scene.Olga))!;

        Assert.Equal(PersonEditOutcome.Done, added);
        Assert.DoesNotContain(timeline.Bands, b => b.Label == "In hospital");
    }

    [Fact]
    public async Task Circumstances_are_bands_ended_ones_included_and_a_Sensitive_one_is_the_neutral_label_for_a_caller_without_access()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "Grieving", start: Today.AddDays(-30), review: Today.AddDays(20));
        await AddCircumstanceAsync(scene.Church, scene.Olga, "In hospital", start: Today.AddDays(-100), end: Today.AddDays(-80));
        await AddCircumstanceAsync(scene.Church, scene.Olga, "New baby", start: Today.AddMonths(-20), end: Today.AddMonths(-18));
        await OpenFieldToViewerAsync(scene.Church, BuiltInField.Circumstance);

        var admin = (await TimelineAsync(AsAdmin(scene.Church), scene.Olga))!;
        var viewer = (await TimelineAsync(await AsViewerAsync(scene.Church), scene.Olga))!;

        Assert.Equal(
            [("In hospital", Today.AddDays(-100), Today.AddDays(-80)), ("Home bound", Today.AddDays(-60), Today), ("Grieving", Today.AddDays(-30), Today)],
            admin.Bands.Select(b => (b.Label, b.Start, b.End)).OrderBy(b => b.Item2));
        Assert.Contains(viewer.Bands, b => b.Label == LabelledItem.NeutralLabel);
        Assert.DoesNotContain(viewer.Bands, b => b.Label == "Grieving");
        Assert.Contains(viewer.Bands, b => b.Label == "Home bound");
    }

    [Fact]
    public async Task A_Viewer_without_the_Circumstance_field_gets_no_bands_at_all()
    {
        var scene = await SceneAsync();

        var viewer = (await TimelineAsync(await AsViewerAsync(scene.Church), scene.Olga))!;

        Assert.Empty(viewer.Bands);
    }
}
