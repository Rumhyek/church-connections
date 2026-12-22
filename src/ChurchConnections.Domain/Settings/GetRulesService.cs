using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets what the Rules section lists. See <see cref="IGetRulesService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="worlds">Loads the Rules, names and snapshot.</param>
public sealed class GetRulesService(IAuthorizeActionProcessor authorize, ILoadRuleWorldProcessor worlds) : IGetRulesService
{
    /// <inheritdoc />
    public async Task<RulesOverview> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        var snapshot = world.Care.Snapshot;

        var inUse = world.SavedRules.Where(r => !r.IsRetired).ToList();
        var items = inUse.ToLookup(
            r => r.Draft.TeamId,
            r =>
            {
                var input = RuleDrafts.ToInput(r.Draft, r.TookEffectOn);
                var covered = RuleCoverage.GetCovered(snapshot, input, world.Today).Count;
                return new RuleListItem(r.Draft.Id!.Value, r.Draft.Name, RuleSentences.Compose(r.Draft, world.Lookups), r.Draft.Unit, covered);
            });

        var teams = world.Lookups.Teams.Where(t => !t.IsRetired)
            .Select(t => new TeamRules(t.Id, t.Name, items[t.Id].ToList()))
            .ToList();

        var retired = world.SavedRules.Where(r => r.IsRetired)
            .Select(r => new RetiredRuleItem(r.Draft.Id!.Value, r.Draft.Name, RuleSentences.Compose(r.Draft, world.Lookups)))
            .ToList();

        return new RulesOverview(
            teams,
            world.Lookups.PersonNamesInOrder(RuleCoverage.Uncovered(snapshot, world.Today)),
            inUse.Count,
            inUse.Select(r => r.Draft.TeamId).Distinct().Count(),
            retired);
    }
}
