using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Insights;

/// <summary>Who may read Insights: the permission decides, never the Role's name or being a Team's Coordinator (ADR 0010).</summary>
public class InsightsAccessTests : InsightsTest
{
    private async Task<(TestChurch Church, int RuleId, IReadOnlyList<(string Who, int Login)> Refused, IReadOnlyList<(string Who, int Login)> Allowed)> SetUpAsync()
    {
        var (church, team, caregivers) = await ChurchWithCaregiversAsync();
        var ruleId = await AddRuleAsync(church, "Monthly test visit", team);
        var viewer = await AddLoginAsync(church, "viewer.insights@example.org");
        var withoutRole = await AddCustomRoleAsync(church, "Care lists only", Permission.SeeCareLists, Permission.SeeTimelines);
        var without = await AddLoginAsync(church, "without.insights@example.org", roleId: withoutRole);
        var coordinator = await AddLoginAsync(church, "coordinator.insights@example.org", personId: caregivers[0]);
        var withRole = await AddCustomRoleAsync(church, "Insights reader", Permission.SeeInsights);
        var with = await AddLoginAsync(church, "with.insights@example.org", roleId: withRole);
        return (church, ruleId,
            [("Viewer", viewer), ("custom Role without See Insights", without), ("Team's Coordinator whose Role lacks it", coordinator)],
            [("Admin", church.AdminLoginId), ("custom Role holding See Insights", with)]);
    }

    [Fact]
    public async Task The_Admin_and_a_custom_Role_holding_See_Insights_may_read_the_chooser_and_a_Rule()
    {
        var (church, ruleId, _, allowed) = await SetUpAsync();

        foreach (var (who, login) in allowed)
        {
            var scope = OpenInsights(church, login);
            var rules = await scope.GetRequiredService<IGetInsightsRulesService>().GetAsync();
            Assert.True(rules.Any(r => r.RuleId == ruleId), $"{who} did not get the Rule.");
            Assert.NotNull(await scope.GetRequiredService<IGetRuleInsightsService>().GetAsync(ruleId));
        }
    }

    [Fact]
    public async Task A_Viewer_a_custom_Role_without_See_Insights_and_a_Coordinator_are_refused_both_Services()
    {
        var (church, ruleId, refused, _) = await SetUpAsync();

        foreach (var (_, login) in refused)
        {
            var scope = OpenInsights(church, login);
            await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetInsightsRulesService>().GetAsync());
            await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetRuleInsightsService>().GetAsync(ruleId));
        }
    }

    [Fact]
    public async Task Nobody_signed_in_is_refused()
    {
        var (church, ruleId, _, _) = await SetUpAsync();
        var scope = OpenInsights(church, null);

        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetInsightsRulesService>().GetAsync());
        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetRuleInsightsService>().GetAsync(ruleId));
    }

    [Fact]
    public async Task A_Rule_of_another_church_is_not_found_and_not_offered()
    {
        var (church, _, _, _) = await SetUpAsync();
        var (other, otherTeam, _) = await ChurchWithCaregiversAsync();
        var otherRule = await AddRuleAsync(other, "Elsewhere visit", otherTeam);

        var scope = OpenInsights(church, church.AdminLoginId);

        Assert.Null(await scope.GetRequiredService<IGetRuleInsightsService>().GetAsync(otherRule));
        Assert.DoesNotContain(await scope.GetRequiredService<IGetInsightsRulesService>().GetAsync(), r => r.ShortName == "Elsewhere visit");
    }
}
