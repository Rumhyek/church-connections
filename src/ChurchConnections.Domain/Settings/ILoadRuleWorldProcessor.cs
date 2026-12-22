using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>Everything the Rule Services work from: the care snapshot, the names, every saved Rule, and today.</summary>
/// <param name="Care">The church's data for the rules module, with Rules in use only, and its Fine tuning values.</param>
/// <param name="Lookups">The names a Rule and a preview use.</param>
/// <param name="SavedRules">Every Rule, retired ones included, in identifier order.</param>
/// <param name="Today">The day to treat as today.</param>
public sealed record RuleWorld(LoadedCare Care, RuleLookups Lookups, IReadOnlyList<SavedRule> SavedRules, DateOnly Today);

/// <summary>
/// Loads a <see cref="RuleWorld"/> for the Rule Services in one step, so each Service asks the same question the same
/// way and none writes its own query for coverage. It uses <see cref="ILoadCareSnapshotProcessor"/> for the snapshot.
/// </summary>
/// <remarks>Implemented by <see cref="LoadRuleWorldProcessor"/>.</remarks>
public interface ILoadRuleWorldProcessor
{
    /// <summary>Loads the current church's Rule world.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The world.</returns>
    Task<RuleWorld> LoadAsync(CancellationToken cancellationToken = default);
}
