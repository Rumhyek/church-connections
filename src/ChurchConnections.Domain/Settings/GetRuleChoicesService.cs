using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Gets what the Rule editor offers. See <see cref="IGetRuleChoicesService"/>.</summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="worlds">Loads the names.</param>
public sealed class GetRuleChoicesService(IAuthorizeActionProcessor authorize, ILoadRuleWorldProcessor worlds) : IGetRuleChoicesService
{
    /// <inheritdoc />
    public async Task<RuleChoices> GetAsync(CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var lookups = (await worlds.LoadAsync(cancellationToken)).Lookups;

        static IReadOnlyList<RuleChoice> Offered(IEnumerable<RuleLookup> items) =>
            items.Where(i => !i.IsRetired).Select(i => new RuleChoice(i.Id, i.Name, i.IsSensitive)).ToList();

        return new RuleChoices(
            Offered(lookups.MembershipStatuses), Offered(lookups.CircumstanceTypes), Offered(lookups.Kinds),
            Offered(lookups.Reasons), Offered(lookups.Teams), RuleSentences.Continuities, RuleSentences.Intervals);
    }
}
