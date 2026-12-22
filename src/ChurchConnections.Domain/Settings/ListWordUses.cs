using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>What uses one word of a list, as counts the section shows and as the test of whether it may be removed.</summary>
/// <param name="Rules">How many Rules, not retired, name the word.</param>
/// <param name="Others">How many Connections (Kind or Reason) or Persons (Membership status or Circumstance type) use the word now.</param>
/// <param name="Needs">How many Needs carry the word. Only a Reason is carried by a Need.</param>
/// <param name="InAnyUse">
/// Whether anything at all refers to the word, including a retired Rule, a removed Connection, an ended Circumstance or a
/// Need. Only a word in no use may be removed, so no record can be left pointing at a word that is gone.
/// </param>
public sealed record WordUse(int Rules, int Others, int Needs, bool InAnyUse)
{
    /// <summary>A word nothing uses.</summary>
    public static WordUse None { get; } = new(0, 0, 0, false);
}

/// <summary>Counts what uses each word of each list. The one place "used by" and "may be removed" are worked out.</summary>
internal static class ListWordUses
{
    /// <summary>Counts the uses of every Kind.</summary>
    public static async Task<IReadOnlyDictionary<int, WordUse>> OfKindsAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var rules = await ActiveRuleCountsAsync(context.RuleAcceptedKinds.Select(j => new Pair { RuleId = j.RuleId, WordId = j.KindId }), context, cancellationToken);
        var anyRule = await ByAsync(context.RuleAcceptedKinds.Select(j => j.KindId), cancellationToken);
        var connections = await ByAsync(context.Connections.Select(c => c.KindId), cancellationToken);
        var anyConnection = await ByAsync(context.Connections.IncludingDeleted().Select(c => c.KindId), cancellationToken);
        return Combine(rules, anyRule, connections, anyConnection, null, null);
    }

    /// <summary>Counts the uses of every Reason.</summary>
    public static async Task<IReadOnlyDictionary<int, WordUse>> OfReasonsAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var rules = await ActiveRuleCountsAsync(context.RuleAcceptedReasons.Select(j => new Pair { RuleId = j.RuleId, WordId = j.ReasonId }), context, cancellationToken);
        var anyRule = await ByAsync(context.RuleAcceptedReasons.Select(j => j.ReasonId), cancellationToken);
        var connections = await ByAsync(context.Connections.Select(c => c.ReasonId), cancellationToken);
        var anyConnection = await ByAsync(context.Connections.IncludingDeleted().Select(c => c.ReasonId), cancellationToken);
        var needs = await ByAsync(context.Needs.Select(n => n.ReasonId), cancellationToken);
        return Combine(rules, anyRule, connections, anyConnection, needs, needs);
    }

    /// <summary>Counts the uses of every Membership status.</summary>
    public static async Task<IReadOnlyDictionary<int, WordUse>> OfMembershipStatusesAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var rules = await ActiveRuleCountsAsync(context.RuleCoveredMembershipStatuses.Select(j => new Pair { RuleId = j.RuleId, WordId = j.MembershipStatusId }), context, cancellationToken);
        var anyRule = await ByAsync(context.RuleCoveredMembershipStatuses.Select(j => j.MembershipStatusId), cancellationToken);
        var persons = await ByAsync(context.Persons.Select(p => p.MembershipStatusId), cancellationToken);
        var anyPerson = await ByAsync(context.Persons.IncludingDeleted().Select(p => p.MembershipStatusId), cancellationToken);

        // Import remembers where a Source system's status text lands, by this status's identifier (ImportMembershipStatusValue).
        // That mapping keeps the status from being removed, since removing it would leave the mapping pointing at nothing.
        foreach (var (statusId, count) in await ByAsync(context.ImportMembershipStatusValues.Select(v => v.MembershipStatusId), cancellationToken))
        {
            anyPerson[statusId] = anyPerson.GetValueOrDefault(statusId) + count;
        }

        return Combine(rules, anyRule, persons, anyPerson, null, null);
    }

    /// <summary>Counts the uses of every Circumstance type. "Others" is the Persons who have it now.</summary>
    public static async Task<IReadOnlyDictionary<int, WordUse>> OfCircumstanceTypesAsync(ChurchConnectionsContext context, CancellationToken cancellationToken)
    {
        var rules = await ActiveRuleCountsAsync(context.RuleCoveredCircumstanceTypes.Select(j => new Pair { RuleId = j.RuleId, WordId = j.CircumstanceTypeId }), context, cancellationToken);
        var anyRule = await ByAsync(context.RuleCoveredCircumstanceTypes.Select(j => j.CircumstanceTypeId), cancellationToken);
        var now = await ByAsync(context.Circumstances.Where(c => c.EndDate == null).Select(c => c.CircumstanceTypeId), cancellationToken);
        // An ended Circumstance is kept as history, so it also keeps its type from being removed.
        var ever = await ByAsync(context.Circumstances.Select(c => c.CircumstanceTypeId), cancellationToken);
        return Combine(rules, anyRule, now, ever, null, null);
    }

    private sealed class Pair
    {
        public int RuleId { get; init; }

        public int WordId { get; init; }
    }

    private static async Task<Dictionary<int, int>> ActiveRuleCountsAsync(IQueryable<Pair> pairs, ChurchConnectionsContext context, CancellationToken cancellationToken) =>
        await (from pair in pairs
               join rule in context.Rules on pair.RuleId equals rule.Id
               group pair by pair.WordId into byWord
               select new { Id = byWord.Key, Count = byWord.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);

    private static async Task<Dictionary<int, int>> ByAsync(IQueryable<int> ids, CancellationToken cancellationToken) =>
        await ids.GroupBy(id => id).Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);

    private static Dictionary<int, WordUse> Combine(
        Dictionary<int, int> rules, Dictionary<int, int> anyRule, Dictionary<int, int> others, Dictionary<int, int> anyOther,
        Dictionary<int, int>? needs, Dictionary<int, int>? anyNeed)
    {
        var ids = rules.Keys.Concat(anyRule.Keys).Concat(others.Keys).Concat(anyOther.Keys)
            .Concat(needs is null ? [] : needs.Keys).Concat(anyNeed is null ? [] : anyNeed.Keys).Distinct();
        return ids.ToDictionary(
            id => id,
            id => new WordUse(
                rules.GetValueOrDefault(id), others.GetValueOrDefault(id), needs?.GetValueOrDefault(id) ?? 0,
                anyRule.ContainsKey(id) || anyOther.ContainsKey(id) || (anyNeed?.ContainsKey(id) ?? false)));
    }
}
