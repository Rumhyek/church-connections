using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The lines the section list shows for Teams, Lists, Mood, Timeline length and Privacy.</summary>
public class SectionSummaryTests : SettingsSectionsTest
{
    private static async Task<SettingsSectionSummary> SummaryAsync(IServiceProvider scope, SettingsSection section) =>
        (await scope.GetRequiredService<IGetSettingsSummaryService>().GetAsync()).Single(s => s.Section == section);

    [Fact]
    public async Task Teams_counts_the_Teams_and_the_distinct_Caregivers()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        Assert.Equal("3 Teams, 0 Caregivers", (await SummaryAsync(admin, SettingsSection.Teams)).Text);

        var ada = await church.AddPersonAsync("Ada", "Wrenfield");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby");
        await church.AddTeamAsync("First", TeamType.Committee, ada, ben);
        await church.AddTeamAsync("Second", TeamType.Standing, ada);

        var summary = await SummaryAsync(admin, SettingsSection.Teams);

        Assert.Equal("5 Teams, 2 Caregivers", summary.Text);
        Assert.False(summary.IsWarning);
    }

    [Fact]
    public async Task Lists_gives_the_count_of_each_list()
    {
        var church = await NewChurchAsync();

        var summary = await SummaryAsync(CallAsAdmin(church), SettingsSection.Lists);

        Assert.Equal("4 Kinds, 8 Reasons, 6 Circumstances, 6 Membership statuses", summary.Text);
        Assert.False(summary.IsWarning);
    }

    [Fact]
    public async Task Mood_names_the_Kinds_that_offer_it_and_warns_when_none_does()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var save = admin.GetRequiredService<ISaveMoodSettingsService>();
        var anchors = (await admin.GetRequiredService<IGetMoodSettingsService>().GetAsync()).Anchors;

        var started = await SummaryAsync(admin, SettingsSection.Mood);
        await save.SaveAsync(new MoodSettingsDraft(anchors, [await church.KindIdAsync("Visit"), await church.KindIdAsync("Call"), await church.KindIdAsync("Card")]));
        var three = await SummaryAsync(admin, SettingsSection.Mood);
        await save.SaveAsync(new MoodSettingsDraft(anchors, [await church.KindIdAsync("Card")]));
        var one = await SummaryAsync(admin, SettingsSection.Mood);
        await save.SaveAsync(new MoodSettingsDraft(anchors, []));
        var none = await SummaryAsync(admin, SettingsSection.Mood);

        Assert.Equal(("Offered on Visit and Call", false), (started.Text, started.IsWarning));
        Assert.Equal("Offered on Visit, Call and Card", three.Text);
        Assert.Equal("Offered on Card", one.Text);
        Assert.Equal(("Offered on no Kind", true), (none.Text, none.IsWarning));
    }

    [Fact]
    public async Task Timeline_length_gives_the_months()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        Assert.Equal("12 months", (await SummaryAsync(admin, SettingsSection.TimelineLength)).Text);

        await admin.GetRequiredService<ISaveTimelineLengthService>().SaveAsync(24);

        Assert.Equal("24 months", (await SummaryAsync(admin, SettingsSection.TimelineLength)).Text);
    }

    [Fact]
    public async Task Privacy_says_whether_notes_are_on_and_how_many_fields_never_print()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var privacy = admin.GetRequiredService<IGetPrivacySettingsService>();
        var started = await SummaryAsync(admin, SettingsSection.Privacy);

        var settings = await privacy.GetAsync();
        await admin.GetRequiredService<ISavePrivacySettingsService>().SaveAsync(new PrivacySettingsDraft(
            true, settings.Fields.Select(f => f with { MayPrint = f.BuiltIn != BuiltInField.Note }).ToList()));
        var one = await SummaryAsync(admin, SettingsSection.Privacy);

        Assert.Equal("Notes off; 3 fields never print", started.Text);
        Assert.Equal("Notes on; 1 field never prints", one.Text);
        Assert.False(one.IsWarning);
    }
}
