using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says what a change to a Rule would do, using the rules module's coverage functions over a replacement set of Rules.
/// See <see cref="IPreviewRuleService"/>. Nothing is written.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="worlds">Loads the Rules, names and snapshot.</param>
/// <param name="fieldAccess">Decides whether Persons selected by a Circumstance may be named.</param>
public sealed class PreviewRuleService(
    IAuthorizeActionProcessor authorize,
    ILoadRuleWorldProcessor worlds,
    IGetFieldAccessProcessor fieldAccess) : IPreviewRuleService
{
    /// <inheritdoc />
    public async Task<RulePreview> PreviewAsync(RuleDraft draft, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        var snapshot = world.Care.Snapshot;
        var lookups = world.Lookups;

        var saved = world.SavedRules.FirstOrDefault(r => !r.IsRetired && r.Draft.Id == draft.Id && draft.Id is not null);
        var input = RuleDrafts.ToInput(draft, saved?.TookEffectOn ?? world.Today);
        var covered = RuleCoverage.GetCovered(snapshot, input, world.Today);
        var replacement = RuleDrafts.WithDraft(snapshot.Rules, draft, input);
        var change = RuleCoverage.PreviewChange(snapshot, world.Today, replacement);
        var mayName = await RuleNameAccess.MayNameAsync(fieldAccess, draft.CircumstanceTypeIds, lookups, cancellationToken);

        int? savedCount = saved is null
            ? null
            : RuleCoverage.GetCovered(snapshot, RuleDrafts.ToInput(saved.Draft, saved.TookEffectOn), world.Today).Count;

        return new RulePreview(
            RuleSentences.Compose(draft, lookups),
            covered.Count,
            draft.Unit == Unit.Household
                ? snapshot.Persons.Count(p => !p.IsDeleted && covered.Any(c => c.Subject.Id == p.HouseholdId))
                : covered.Count,
            savedCount,
            mayName ? CoveredNames(draft.Unit, covered, lookups) : [],
            lookups.PersonNamesInOrder(change.NewlyUncoveredPersonIds),
            mayName ? lookups.PersonNamesInOrder(change.NewlyCoveredPersonIds) : [],
            lookups.PersonNamesInOrder(RuleCoverage.Uncovered(snapshot, world.Today, replacement)),
            RuleDrafts.Problems(draft, lookups));
    }

    /// <inheritdoc />
    public async Task<RuleRetirePreview?> PreviewRetireAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        var snapshot = world.Care.Snapshot;

        var rule = world.SavedRules.FirstOrDefault(r => !r.IsRetired && r.Draft.Id == ruleId);
        if (rule is null)
        {
            return null;
        }

        var change = RuleCoverage.PreviewChange(snapshot, world.Today, snapshot.Rules.Where(r => r.Id != ruleId).ToList());
        var mayName = await RuleNameAccess.MayNameAsync(fieldAccess, rule.Draft.CircumstanceTypeIds, world.Lookups, cancellationToken);
        var team = world.Lookups.Teams.FirstOrDefault(t => t.Id == rule.Draft.TeamId)?.Name ?? "no Team";
        return new RuleRetirePreview(rule.Draft.Name, team, mayName ? world.Lookups.PersonNamesInOrder(change.NewlyUncoveredPersonIds) : []);
    }

    private static IReadOnlyList<string> CoveredNames(Unit unit, IReadOnlyList<CoveredSubject> covered, RuleLookups lookups) =>
        unit == Unit.Household
            ? covered.Select(c => lookups.HouseholdName(c.Subject.Id)).Order(StringComparer.CurrentCultureIgnoreCase).ToList()
            : lookups.PersonNamesInOrder(covered.Select(c => c.Subject.Id));
}
