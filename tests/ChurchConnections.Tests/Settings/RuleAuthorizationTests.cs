using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>Every Service behind the Rules section refuses anyone who is not an Admin (ADR 0010): a Viewer, a custom Role, and a Team's Coordinator.</summary>
public class RuleAuthorizationTests : RulesTest
{
    [Fact]
    public async Task Every_Rules_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var church = await NewChurchAsync();
        var ruleId = await church.RuleIdAsync("Weekly hospital visit");
        var draft = await DraftOfAsync(church, "Weekly hospital visit");

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["summary"] = () => scope.GetRequiredService<IGetSettingsSummaryService>().GetAsync(),
                ["list"] = () => scope.GetRequiredService<IGetRulesService>().GetAsync(),
                ["one"] = () => scope.GetRequiredService<IGetRuleService>().GetAsync(ruleId),
                ["new"] = () => scope.GetRequiredService<IGetRuleService>().GetNewAsync(),
                ["choices"] = () => scope.GetRequiredService<IGetRuleChoicesService>().GetAsync(),
                ["preview"] = () => scope.GetRequiredService<IPreviewRuleService>().PreviewAsync(draft),
                ["preview retire"] = () => scope.GetRequiredService<IPreviewRuleService>().PreviewRetireAsync(ruleId),
                ["save"] = () => scope.GetRequiredService<ISaveRuleService>().SaveAsync(draft with { IntervalDays = 14 }),
                ["retire"] = () => scope.GetRequiredService<IRetireRuleService>().RetireAsync(ruleId),
                ["restore"] = () => scope.GetRequiredService<IRestoreRuleService>().RestoreAsync(ruleId),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        // Nothing changed.
        var after = await AdminService<IGetRuleService>(church).GetAsync(ruleId);
        Assert.Equal(7, after!.IntervalDays);
    }
}
