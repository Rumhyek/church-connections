using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Insights;

/// <summary>Gets the Insights of one Rule. See <see cref="IGetRuleInsightsService"/>.</summary>
/// <param name="authorize">Asks whether the current Login holds See Insights.</param>
/// <param name="worlds">Loads the Rules, names and the snapshot.</param>
public sealed class GetRuleInsightsService(IAuthorizeActionProcessor authorize, ILoadRuleWorldProcessor worlds) : IGetRuleInsightsService
{
    /// <inheritdoc />
    public async Task<RuleInsights?> GetAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeInsights, cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        var saved = world.SavedRules.FirstOrDefault(r => r.Draft.Id == ruleId && !r.IsRetired);
        if (saved is null)
        {
            return null;
        }

        var sentence = RuleSentences.Compose(saved.Draft, world.Lookups);
        var team = world.Lookups.Teams.First(t => t.Id == saved.Draft.TeamId);
        return new RuleInsights(
            ruleId, saved.Draft.Name, $"{sentence.Text} {sentence.ReasonText}", team.Name, null,
            world.Care.FineTuning.InsightsMinimumConnectionsWithMood, world.Care.FineTuning.InsightsLittleLatePercent,
            world.Care.FineTuning.ContinuityWindowConnections, [], [], [], [], new LiftScale(0, 1.5), "", "", "", "", [], "", "");
    }
}
