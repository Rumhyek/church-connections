using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Validates and saves a new or changed Rule. See <see cref="ISaveRuleService"/>. A new Rule takes effect on the day it
/// is saved, so the Persons it covers start their Interval then and are not Overdue on day one (ADR 0011); a changed
/// Rule keeps the day it took effect. The audit table records the change inside <c>SaveChangesAsync</c>.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="worlds">Loads the names to validate against.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveRuleService(
    IAuthorizeActionProcessor authorize,
    ILoadRuleWorldProcessor worlds,
    IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveRuleService
{
    /// <inheritdoc />
    public async Task<SaveRuleResult> SaveAsync(RuleDraft draft, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);

        var problems = RuleDrafts.Problems(draft, world.Lookups);
        if (problems.Count > 0)
        {
            return new SaveRuleResult(null, problems);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        Rule rule;
        if (draft.Id is null)
        {
            rule = new Rule { Name = draft.Name.Trim(), TookEffectOn = world.Today };
            context.Rules.Add(rule);
        }
        else
        {
            var found = await context.Rules
                .Include(r => r.AcceptedKinds).Include(r => r.AcceptedReasons)
                .Include(r => r.CoveredMembershipStatuses).Include(r => r.CoveredCircumstanceTypes)
                .AsSplitQuery()
                .SingleOrDefaultAsync(r => r.Id == draft.Id, cancellationToken);
            if (found is null)
            {
                return new SaveRuleResult(null, ["That Rule is no longer there. It may have been retired."]);
            }

            rule = found;
            rule.Name = draft.Name.Trim();
        }

        rule.TeamId = draft.TeamId;
        rule.Unit = draft.Unit;
        rule.Continuity = draft.Continuity;
        rule.IntervalDays = draft.IntervalDays;

        // The sets are replaced by difference, so a row that stays is not touched and the audit records only what changed.
        Sync(context.RuleAcceptedKinds, rule.AcceptedKinds, draft.KindIds, j => j.KindId, id => new RuleAcceptedKind { KindId = id });
        Sync(context.RuleAcceptedReasons, rule.AcceptedReasons, draft.ReasonIds, j => j.ReasonId, id => new RuleAcceptedReason { ReasonId = id });
        Sync(context.RuleCoveredMembershipStatuses, rule.CoveredMembershipStatuses, draft.MembershipStatusIds, j => j.MembershipStatusId, id => new RuleCoveredMembershipStatus { MembershipStatusId = id });
        Sync(context.RuleCoveredCircumstanceTypes, rule.CoveredCircumstanceTypes, draft.CircumstanceTypeIds, j => j.CircumstanceTypeId, id => new RuleCoveredCircumstanceType { CircumstanceTypeId = id });

        await context.SaveChangesAsync(cancellationToken);
        return new SaveRuleResult(rule.Id, []);
    }

    private static void Sync<TJoin>(DbSet<TJoin> table, List<TJoin> current, IReadOnlyList<int> wanted, Func<TJoin, int> idOf, Func<int, TJoin> create)
        where TJoin : class
    {
        var wantedIds = wanted.ToHashSet();
        var remove = current.Where(j => !wantedIds.Contains(idOf(j))).ToList();
        table.RemoveRange(remove);
        foreach (var gone in remove)
        {
            current.Remove(gone);
        }

        var have = current.Select(idOf).ToHashSet();
        foreach (var id in wantedIds.Where(id => !have.Contains(id)))
        {
            current.Add(create(id));
        }
    }
}
