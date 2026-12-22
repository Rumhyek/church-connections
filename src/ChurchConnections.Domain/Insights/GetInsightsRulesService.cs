using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// Gets the Rules the Insights chooser offers. Retired Rules are not offered: their saved counts stopped when they were
/// retired. See <see cref="IGetInsightsRulesService"/>.
/// </summary>
/// <param name="authorize">Asks whether the current Login holds See Insights.</param>
/// <param name="worlds">Loads the Rules, their names and the Teams.</param>
public sealed class GetInsightsRulesService(IAuthorizeActionProcessor authorize, ILoadRuleWorldProcessor worlds) : IGetInsightsRulesService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<InsightsRuleChoice>> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeInsights, cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);

        var teamOrder = world.Lookups.Teams.Select((team, index) => (team.Id, index)).ToDictionary(t => t.Id, t => t.index);
        return world.SavedRules
            .Where(r => !r.IsRetired)
            .OrderBy(r => teamOrder.GetValueOrDefault(r.Draft.TeamId, int.MaxValue))
            .ThenBy(r => r.Draft.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.Draft.Id)
            .Select(r =>
            {
                var sentence = RuleSentences.Compose(r.Draft, world.Lookups);
                var team = world.Lookups.Teams.First(t => t.Id == r.Draft.TeamId);
                return new InsightsRuleChoice(r.Draft.Id!.Value, r.Draft.Name, $"{sentence.Text} {sentence.ReasonText}", team.Id, team.Name);
            })
            .ToList();
    }
}
