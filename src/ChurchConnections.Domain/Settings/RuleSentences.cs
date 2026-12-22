using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Composes a Rule's sentence, in one place, as text and as the parts the editor draws (ADR 0003). The Rules list, the
/// editor, Insights and every other page that names a Rule read the sentence from here, so it is never assembled twice.
/// </summary>
/// <remarks>
/// Pure: it reads names from <see cref="RuleLookups"/> and nothing else. The form is "Every [Membership statuses joined
/// with or] [Unit] [who is / with someone who is, then the Circumstances joined with or] should receive [a or an, then
/// the Kinds joined with or] from [Continuity wording] in [Team] [Interval wording]." and "It counts Connections whose
/// Reason is [Reasons joined with or]." The tests reach it through <see cref="IGetRulesService"/> and <see cref="IPreviewRuleService"/>.
/// </remarks>
public static class RuleSentences
{
    /// <summary>The Continuity values with the words they take in the sentence, in the order the editor offers them.</summary>
    public static IReadOnlyList<ContinuityChoice> Continuities { get; } =
    [
        new(Continuity.SameCaregiver, "the same Caregiver"),
        new(Continuity.SmallSet, "a small set of Caregivers"),
        new(Continuity.Rotate, "someone different each time"),
        new(Continuity.Any, "anyone"),
    ];

    /// <summary>The Intervals the editor offers, with the words they take in the sentence.</summary>
    public static IReadOnlyList<IntervalChoice> Intervals { get; } =
    [
        new(7, "every week"),
        new(14, "every two weeks"),
        new(30, "every month"),
        new(61, "every two months"),
        new(91, "every three months"),
        new(182, "every six months"),
        new(365, "every year"),
    ];

    /// <summary>Composes the sentence of a draft.</summary>
    /// <param name="draft">The Rule's parts.</param>
    /// <param name="lookups">The names.</param>
    /// <returns>The sentence in parts and as text.</returns>
    public static RuleSentence Compose(RuleDraft draft, RuleLookups lookups)
    {
        var who = Who(draft, lookups);
        var kind = Kind(draft, lookups);
        var continuity = Continuities.FirstOrDefault(c => c.Value == draft.Continuity)?.Wording ?? "anyone";
        var team = lookups.Teams.FirstOrDefault(t => t.Id == draft.TeamId)?.Name ?? "no Team";
        var interval = Intervals.FirstOrDefault(i => i.Days == draft.IntervalDays)?.Wording ?? $"every {draft.IntervalDays} days";

        var reasons = Chosen(lookups.Reasons, draft.ReasonIds).Select(r => r.Name).ToList();
        var anyReason = reasons.Count == 0;
        var reasonLead = anyReason ? "It counts Connections of" : "It counts Connections whose Reason is";
        var reasonPart = anyReason ? "any Reason" : JoinOr(reasons);

        return new RuleSentence(
            who, kind, continuity, team, interval, reasonLead, reasonPart,
            $"Every {who} should receive {kind} from {continuity} in {team} {interval}.",
            $"{reasonLead} {reasonPart}.");
    }

    private static string Who(RuleDraft draft, RuleLookups lookups)
    {
        var unit = draft.Unit == Unit.Household ? "Household" : "Person";
        var statuses = Chosen(lookups.MembershipStatuses, draft.MembershipStatusIds).Select(s => s.Name.ToLowerInvariant()).ToList();
        var text = statuses.Count == 0 ? $"(no Membership status) {unit}" : $"{JoinOr(statuses)} {unit}";

        var phrases = Chosen(lookups.CircumstanceTypes, draft.CircumstanceTypeIds).Select(c => CircumstancePhrase(c.Name)).ToList();
        if (phrases.Count == 0)
        {
            return text;
        }

        // "is home bound or in hospital", not "is home bound or is in hospital".
        var body = phrases.All(p => p.StartsWith("is ", StringComparison.Ordinal))
            ? "is " + JoinOr(phrases.Select(p => p[3..]).ToList())
            : JoinOr(phrases);
        return draft.Unit == Unit.Household ? $"{text} with someone who {body}" : $"{text} who {body}";
    }

    private static string Kind(RuleDraft draft, RuleLookups lookups)
    {
        var kinds = Chosen(lookups.Kinds, draft.KindIds).Select(k => k.Name.ToLowerInvariant()).ToList();
        return kinds.Count == 0 ? "(no Kind)" : $"{Article(kinds[0])} {JoinOr(kinds)}";
    }

    private static string CircumstancePhrase(string name) => name switch
    {
        "New baby" => "has a new baby",
        "New member" => "is a new member",
        _ => "is " + name.ToLowerInvariant(),
    };

    private static IEnumerable<RuleLookup> Chosen(IReadOnlyList<RuleLookup> all, IReadOnlyList<int> ids) => all.Where(item => ids.Contains(item.Id));

    private static string Article(string word) => "aeiou".Contains(word[0]) ? "an" : "a";

    /// <summary>Joins words with "or", with commas before the last when there are three or more.</summary>
    private static string JoinOr(IReadOnlyList<string> words) => words.Count switch
    {
        0 => "",
        1 => words[0],
        2 => $"{words[0]} or {words[1]}",
        _ => string.Join(", ", words.Take(words.Count - 1)) + " or " + words[^1],
    };
}
