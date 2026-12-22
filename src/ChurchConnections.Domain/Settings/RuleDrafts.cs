using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// What the Rule Services do with a <see cref="RuleDraft"/>: say what is missing from it, turn it into the rules
/// module's input, and work out who it covers. Pure.
/// </summary>
public static class RuleDrafts
{
    /// <summary>The identifier a draft that is not saved yet is given inside the rules module, so it never matches a saved Rule.</summary>
    public const int UnsavedRuleId = -1;

    /// <summary>Says what must be fixed before a draft can be saved. The same words are shown under "Before you can save".</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="lookups">The names, to refuse an identifier that is not this church's or has been retired.</param>
    /// <returns>The problems in plain words. Empty when the draft can be saved.</returns>
    public static IReadOnlyList<string> Problems(RuleDraft draft, RuleLookups lookups)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(draft.Name))
        {
            problems.Add("Give the Rule a short name.");
        }

        if (draft.MembershipStatusIds.Count == 0)
        {
            problems.Add("Choose at least one Membership status, under \u201cwho this Rule covers\u201d.");
        }

        if (draft.KindIds.Count == 0)
        {
            problems.Add("Choose at least one Kind.");
        }

        if (!lookups.Teams.Any(t => t.Id == draft.TeamId && !t.IsRetired))
        {
            problems.Add("Choose a Team.");
        }

        if (!RuleSentences.Intervals.Any(i => i.Days == draft.IntervalDays))
        {
            problems.Add("Choose how often.");
        }

        if (!Enum.IsDefined(draft.Unit) || !Enum.IsDefined(draft.Continuity))
        {
            problems.Add("Choose who goes and whom the Rule covers.");
        }

        // An identifier the church does not offer: another church's, or one retired from its list since the editor opened.
        if (Unknown(draft.MembershipStatusIds, lookups.MembershipStatuses)
            || Unknown(draft.CircumstanceTypeIds, lookups.CircumstanceTypes)
            || Unknown(draft.KindIds, lookups.Kinds)
            || Unknown(draft.ReasonIds, lookups.Reasons))
        {
            problems.Add("One of the choices is no longer on the church's lists. Choose again.");
        }

        return problems;
    }

    /// <summary>Turns a draft into the rules module's input.</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="tookEffectOn">The day the Rule took effect: its saved day, or today for a Rule not saved yet.</param>
    /// <returns>The input, with <see cref="UnsavedRuleId"/> as identifier for a Rule not saved yet.</returns>
    public static RuleInput ToInput(RuleDraft draft, DateOnly tookEffectOn) => new(
        draft.Id ?? UnsavedRuleId,
        draft.TeamId,
        draft.Unit,
        draft.Continuity,
        draft.IntervalDays,
        tookEffectOn,
        draft.KindIds.ToHashSet(),
        draft.ReasonIds.ToHashSet(),
        draft.MembershipStatusIds.ToHashSet(),
        draft.CircumstanceTypeIds.ToHashSet());

    /// <summary>Gets the Rules as they would be if the draft were saved: the saved Rules with this one replaced, or added when it is new.</summary>
    /// <param name="saved">The Rules in use now.</param>
    /// <param name="draft">The draft.</param>
    /// <param name="draftInput">The draft as the rules module's input.</param>
    /// <returns>The replacement set.</returns>
    public static IReadOnlyList<RuleInput> WithDraft(IReadOnlyList<RuleInput> saved, RuleDraft draft, RuleInput draftInput) =>
        saved.Where(r => r.Id != draft.Id).Append(draftInput).ToList();

    private static bool Unknown(IReadOnlyList<int> ids, IReadOnlyList<RuleLookup> offered) =>
        ids.Any(id => !offered.Any(o => o.Id == id && !o.IsRetired));
}
