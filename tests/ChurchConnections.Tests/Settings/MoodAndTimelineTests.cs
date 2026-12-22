using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The Mood section and the Timeline length section: their Services, and what the pages that read them then show.</summary>
public class MoodAndTimelineTests : SettingsSectionsTest
{
    private static readonly string[] Reworded = ["Struggling", "Down", "Okay", "Good", "Wonderful"];

    private static Task<MoodSettings> MoodAsync(IServiceProvider scope) => scope.GetRequiredService<IGetMoodSettingsService>().GetAsync();

    [Fact]
    public async Task A_new_church_has_five_Anchors_in_face_order_and_Mood_offered_on_Visit_and_Call()
    {
        var church = await NewChurchAsync();

        var mood = await MoodAsync(CallAsAdmin(church));

        Assert.Equal(["Distressed", "Low", "Neutral", "Content", "Joyful"], mood.Anchors.ToArray());
        Assert.Equal(
            [("Visit", true), ("Call", true), ("Card", false), ("Message", false)],
            mood.Kinds.Select(k => (k.Name, k.OffersMood)).ToArray());
    }

    [Fact]
    public async Task Saved_Anchors_and_Kinds_are_what_the_Log_form_then_returns()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var card = await church.KindIdAsync("Card");
        var call = await church.KindIdAsync("Call");

        var result = await admin.GetRequiredService<ISaveMoodSettingsService>().SaveAsync(new MoodSettingsDraft(Reworded, [card, call]));

        Assert.True(result.IsSaved);
        var mood = await MoodAsync(admin);
        Assert.Equal(Reworded, mood.Anchors.ToArray());
        Assert.Equal(["Call", "Card"], mood.Kinds.Where(k => k.OffersMood).Select(k => k.Name).Order().ToArray());
        var form = await admin.GetRequiredService<IGetLogConnectionFormService>().GetAsync(LogStart.Empty);
        Assert.Equal(Reworded, form.Choices.MoodAnchors.ToArray());
        Assert.Equal(["Call", "Card"], form.Choices.Kinds.Where(k => k.OffersMood).Select(k => k.Name).Order().ToArray());
        Assert.False(form.Choices.Kinds.Single(k => k.Name == "Visit").OffersMood);
    }

    [Fact]
    public async Task Saving_with_no_Kind_offering_Mood_is_allowed()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);

        var result = await admin.GetRequiredService<ISaveMoodSettingsService>().SaveAsync(new MoodSettingsDraft(Reworded, []));

        Assert.True(result.IsSaved);
        Assert.DoesNotContain((await MoodAsync(admin)).Kinds, k => k.OffersMood);
    }

    [Fact]
    public async Task Other_than_five_Anchors_an_Anchor_with_no_words_or_a_Kind_that_is_not_there_is_refused_and_nothing_is_saved()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Another Church");
        var admin = CallAsAdmin(church);
        var save = admin.GetRequiredService<ISaveMoodSettingsService>();

        var four = await save.SaveAsync(new MoodSettingsDraft(Reworded.Take(4).ToList(), []));
        var six = await save.SaveAsync(new MoodSettingsDraft([.. Reworded, "Extra"], []));
        var blank = await save.SaveAsync(new MoodSettingsDraft(["Struggling", "  ", "Okay", "Good", "Wonderful"], []));
        var theirKind = await save.SaveAsync(new MoodSettingsDraft(Reworded, [await other.KindIdAsync("Visit")]));

        Assert.All(new[] { four, six, blank, theirKind }, r => Assert.False(r.IsSaved));
        var mood = await MoodAsync(admin);
        Assert.Equal("Distressed", mood.Anchors[0]);
        Assert.Contains(mood.Kinds, k => k.OffersMood);
    }

    [Fact]
    public async Task A_new_church_has_a_Timeline_length_of_12_months_and_each_of_the_four_choices_is_saved_and_returned()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var get = admin.GetRequiredService<IGetTimelineLengthService>();
        var save = admin.GetRequiredService<ISaveTimelineLengthService>();
        Assert.Equal(12, await get.GetAsync());

        foreach (var months in new[] { 6, 18, 24, 12 })
        {
            Assert.True((await save.SaveAsync(months)).IsSaved);
            Assert.Equal(months, await get.GetAsync());
        }
    }

    [Fact]
    public async Task Any_other_Timeline_length_is_refused_and_the_length_stays()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        await admin.GetRequiredService<ISaveTimelineLengthService>().SaveAsync(18);

        foreach (var months in new[] { 0, 3, 7, 13, 36, -12 })
        {
            Assert.False((await admin.GetRequiredService<ISaveTimelineLengthService>().SaveAsync(months)).IsSaved);
        }

        Assert.Equal(18, await admin.GetRequiredService<IGetTimelineLengthService>().GetAsync());
    }

    [Fact]
    public async Task The_Person_page_and_its_Timeline_follow_the_saved_length_for_everyone()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Fay", "Visitee");
        var viewer = await AddLoginAsync(church, "viewer@example.org");
        await CallAsAdmin(church).GetRequiredService<ISaveTimelineLengthService>().SaveAsync(24);

        var viewerScope = Call(church, viewer);
        var page = await viewerScope.GetRequiredService<IGetPersonService>().GetAsync(person);
        var timeline = await viewerScope.GetRequiredService<IGetPersonTimelineService>().GetAsync(person);

        Assert.Equal(24, page!.TimelineMonths);
        Assert.Equal(24, timeline!.Months);
        Assert.Equal(24, await viewerScope.GetRequiredService<IGetTimelineLengthService>().GetAsync());
    }

    [Fact]
    public async Task Every_Mood_and_save_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator_and_the_length_may_be_read_by_them()
    {
        var church = await NewChurchAsync();

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["get mood"] = () => scope.GetRequiredService<IGetMoodSettingsService>().GetAsync(),
                ["save mood"] = () => scope.GetRequiredService<ISaveMoodSettingsService>().SaveAsync(new MoodSettingsDraft(Reworded, [])),
                ["save length"] = () => scope.GetRequiredService<ISaveTimelineLengthService>().SaveAsync(6),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }

            Assert.Equal(12, await scope.GetRequiredService<IGetTimelineLengthService>().GetAsync());
        }

        Assert.Equal("Distressed", (await MoodAsync(CallAsAdmin(church))).Anchors[0]);
    }

    [Fact]
    public async Task Nobody_signed_in_may_not_read_the_Timeline_length()
    {
        var church = await NewChurchAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => Call(church, 0).GetRequiredService<IGetTimelineLengthService>().GetAsync());
    }

    [Fact]
    public async Task Another_churchs_Mood_and_length_are_never_changed()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Another Church");

        await CallAsAdmin(church).GetRequiredService<ISaveTimelineLengthService>().SaveAsync(6);
        await CallAsAdmin(church).GetRequiredService<ISaveMoodSettingsService>().SaveAsync(new MoodSettingsDraft(Reworded, []));

        Assert.Equal(12, await CallAsAdmin(other).GetRequiredService<IGetTimelineLengthService>().GetAsync());
        Assert.Equal("Distressed", (await MoodAsync(CallAsAdmin(other))).Anchors[0]);
        await using var context = other.Context();
        Assert.Equal(2, await context.Kinds.CountAsync(k => k.OffersMood));
    }
}
