using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>Loads the <see cref="RuleWorld"/>. Retired lookups and Rules are read too, so a Rule that names one still reads as a sentence.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="care">Loads the snapshot for the rules module.</param>
/// <param name="time">Says what today is.</param>
public sealed class LoadRuleWorldProcessor(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor care,
    TimeProvider time) : ILoadRuleWorldProcessor
{
    /// <inheritdoc />
    public async Task<RuleWorld> LoadAsync(CancellationToken cancellationToken = default)
    {
        var loaded = await care.LoadAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var lookups = await RuleLookupsLoader.LoadAsync(context, cancellationToken);
        var rules = await RuleLookupsLoader.RulesWithPartsAsync(context, cancellationToken);
        var saved = rules.Select(r => new SavedRule(RuleLookupsLoader.DraftOf(r), r.TookEffectOn, r.IsDeleted)).ToList();

        return new RuleWorld(loaded, lookups, saved, ChurchDay.Today(time));
    }
}
