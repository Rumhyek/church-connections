using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets one Rule as an editable draft, or the starting draft for a new one. See <see cref="IGetRuleService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="worlds">Loads the Rules and the names.</param>
public sealed class GetRuleService(IAuthorizeActionProcessor authorize, ILoadRuleWorldProcessor worlds) : IGetRuleService
{
    /// <inheritdoc />
    public async Task<RuleDraft?> GetAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        return world.SavedRules.FirstOrDefault(r => !r.IsRetired && r.Draft.Id == ruleId)?.Draft;
    }

    /// <inheritdoc />
    public async Task<RuleDraft> GetNewAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var lookups = (await worlds.LoadAsync(cancellationToken)).Lookups;

        // A complete sentence to rewrite and not a blank form: the first Team, Kind and Reason, and the Membership statuses of
        // members and regular attenders, found by name since they are a church's own list.
        static IReadOnlyList<int> First(IEnumerable<RuleLookup> items) => items.Where(i => !i.IsRetired).Take(1).Select(i => i.Id).ToList();
        var statuses = lookups.MembershipStatuses
            .Where(s => !s.IsRetired && (s.Name == "Member" || s.Name == "Regular attender"))
            .Select(s => s.Id).ToList();

        return new RuleDraft(
            null, "", First(lookups.Teams).FirstOrDefault(), ChurchConnections.Abstractions.Settings.Unit.Person,
            statuses, [], First(lookups.Kinds), First(lookups.Reasons),
            ChurchConnections.Abstractions.Settings.Continuity.Any, 30);
    }
}
