using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>What the Rules list shows, through <see cref="IGetRulesService"/>, and the lines of the section list, through <see cref="IGetSettingsSummaryService"/>.</summary>
public class GetRulesTests : RulesTest
{
    [Fact]
    public async Task Rules_are_grouped_under_their_Team_as_sentences()
    {
        var church = await NewChurchAsync();

        var overview = await AdminService<IGetRulesService>(church).GetAsync();

        Assert.Equal(["Elders", "We Care Committee", "Pastor"], overview.Teams.Select(t => t.TeamName));
        var elders = Assert.Single(overview.Teams[0].Rules);
        Assert.Equal("Yearly Elder visit", elders.Name);
        Assert.Equal("Every member Household should receive a visit from the same Caregiver in Elders every year.", elders.Sentence.Text);
        Assert.Equal("It counts Connections whose Reason is Elder visit.", elders.Sentence.ReasonText);
        Assert.Equal(Unit.Household, elders.Unit);
        Assert.Equal(["New member visit", "Weekly hospital visit"], overview.Teams[2].Rules.Select(r => r.Name));
        Assert.Equal(4, overview.RuleCount);
        Assert.Equal(3, overview.TeamsWithRulesCount);
    }

    [Fact]
    public async Task A_Household_Rule_counts_Households_and_a_Person_Rule_counts_Persons()
    {
        var small = await SmallChurchAsync();

        var overview = await AdminService<IGetRulesService>(small.Church).GetAsync();

        var rules = overview.Teams.SelectMany(t => t.Rules).ToDictionary(r => r.Name);
        Assert.Equal(2, rules["Yearly Elder visit"].CoverCount);   // the Alderwick and Elmstead Households
        Assert.Equal(2, rules["Monthly home bound visit"].CoverCount); // Cora and Eli
        Assert.Equal(0, rules["Weekly hospital visit"].CoverCount);
    }

    [Fact]
    public async Task Persons_no_Rule_covers_are_named_and_nobody_is_named_when_everyone_is_covered()
    {
        var small = await SmallChurchAsync();

        var overview = await AdminService<IGetRulesService>(small.Church).GetAsync();

        // Hal is Inactive, so never reported.
        Assert.Equal(["Bram Bramford", "Dov Dunstead", "Fay Fenwick", "Gus Fenwick"], overview.UncoveredNames);

        var calm = await NewChurchAsync("Calm church");
        await calm.AddPersonAsync("Ivo", "Ironwood");
        Assert.Empty((await AdminService<IGetRulesService>(calm).GetAsync()).UncoveredNames);
    }

    [Fact]
    public async Task A_Team_with_no_Rules_is_still_listed()
    {
        var church = await NewChurchAsync();
        var caregiver = await church.AddPersonAsync("Jory", "Juniper");
        await church.AddTeamAsync("Garden Team", ChurchConnections.Abstractions.Settings.TeamType.Committee, caregiver);

        var overview = await AdminService<IGetRulesService>(church).GetAsync();

        var garden = overview.Teams.Single(t => t.TeamName == "Garden Team");
        Assert.Empty(garden.Rules);
    }

    [Fact]
    public async Task Another_churchs_Rules_and_Persons_are_absent()
    {
        var first = await NewChurchAsync("First church");
        var second = await NewChurchAsync("Second church");
        await second.AddPersonAsync("Kell", "Kestrel", status: "Regular attender");
        var secondTeamCaregiver = await second.AddPersonAsync("Lyra", "Larkspur");
        await second.AddTeamAsync("Second church only", ChurchConnections.Abstractions.Settings.TeamType.Committee, secondTeamCaregiver);

        var overview = await AdminService<IGetRulesService>(first).GetAsync();

        Assert.DoesNotContain(overview.Teams, t => t.TeamName == "Second church only");
        Assert.Empty(overview.UncoveredNames);
        Assert.Equal(4, overview.RuleCount);
    }

    [Fact]
    public async Task The_Rules_line_counts_Rules_and_Teams_and_warns_only_when_someone_is_Uncovered()
    {
        var calm = await NewChurchAsync("Calm church");
        var calmLine = (await AdminService<IGetSettingsSummaryService>(calm).GetAsync())[0];
        Assert.Equal(SettingsSection.Rules, calmLine.Section);
        Assert.Equal("4 Rules across 3 Teams", calmLine.Text);
        Assert.False(calmLine.IsWarning);

        var small = await SmallChurchAsync();
        var line = (await AdminService<IGetSettingsSummaryService>(small.Church).GetAsync())[0];
        Assert.Equal("4 Rules across 3 Teams; 4 Uncovered", line.Text);
        Assert.True(line.IsWarning);
    }

    [Fact]
    public async Task All_nine_sections_are_returned_in_order_and_one_nobody_has_supplied_a_line_for_has_no_text()
    {
        var church = await NewChurchAsync();
        var authorize = AsAdmin(church).GetRequiredService<IAuthorizeActionProcessor>();

        // Only the Rules line is supplied here, as when no sibling ticket has built its section.
        var rulesLine = AsAdmin(church).GetServices<IGetSettingsSectionSummaryProcessor>().Single(p => p.Section == SettingsSection.Rules);
        var summaries = await new GetSettingsSummaryService(authorize, [rulesLine]).GetAsync();

        Assert.Equal(
            [SettingsSection.Rules, SettingsSection.Teams, SettingsSection.Lists, SettingsSection.Mood, SettingsSection.TimelineLength,
             SettingsSection.Privacy, SettingsSection.LoginsAndRoles, SettingsSection.Import, SettingsSection.FineTuning],
            summaries.Select(s => s.Section));
        Assert.NotNull(summaries[0].Text);
        Assert.All(summaries.Skip(1), s => { Assert.Null(s.Text); Assert.False(s.IsWarning); });
    }
}
