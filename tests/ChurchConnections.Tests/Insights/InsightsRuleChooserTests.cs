using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Insights;

/// <summary>The Rules Insights offers to choose from: Team by Team, with each Rule's sentence.</summary>
public class InsightsRuleChooserTests : InsightsTest
{
    [Fact]
    public async Task Rules_come_back_in_Team_order_with_each_sentence_and_Team_name()
    {
        var church = await NewChurchAsync();
        var one = await church.AddPersonAsync("Ona", "Carewell", status: "Inactive");
        var first = await church.AddTeamAsync("First Test Team", TeamType.Committee, one);
        var second = await church.AddTeamAsync("Second Test Team", TeamType.Standing, one);
        await AddRuleAsync(church, "Zed weekly", second, intervalDays: 7);
        await AddRuleAsync(church, "Alpha monthly", second);
        await AddRuleAsync(church, "Mid yearly", first, intervalDays: 365);

        var rules = await OpenInsights(church, church.AdminLoginId).GetRequiredService<IGetInsightsRulesService>().GetAsync();
        var mine = rules.Where(r => r.TeamName.EndsWith("Test Team")).ToList();

        Assert.Equal(["Mid yearly", "Alpha monthly", "Zed weekly"], mine.Select(r => r.ShortName));
        Assert.Equal(["First Test Team", "Second Test Team", "Second Test Team"], mine.Select(r => r.TeamName));
        Assert.Contains("every year", mine[0].Sentence);
        Assert.Contains("every week", mine[2].Sentence);
    }

    [Fact]
    public async Task A_retired_Rule_is_not_offered_and_has_no_Insights()
    {
        var (church, team, _) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Soon retired", team);
        await using (var context = church.Context())
        {
            var rule = context.Rules.Single(r => r.Id == ruleId);
            rule.IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var scope = OpenInsights(church, church.AdminLoginId);

        Assert.DoesNotContain(await scope.GetRequiredService<IGetInsightsRulesService>().GetAsync(), r => r.ShortName == "Soon retired");
        Assert.Null(await scope.GetRequiredService<IGetRuleInsightsService>().GetAsync(ruleId));
    }
}
