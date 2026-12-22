using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Which Persons and Households each Rule covers, since when, and who no Rule covers. Pure: every function takes the
/// snapshot and the day to treat as today.
/// </summary>
/// <remarks>
/// The definitions are those of ADR 0003 and ADR 0011. A Person matches a Rule when their Membership status is one the
/// Rule covers and either the Rule selects on no Circumstance type or the Person has a listed type in force that day. A
/// Person Rule covers the Persons who match; a Household Rule covers each Household with at least one Person who
/// matches. Used by <see cref="RuleStates"/>, <see cref="TeamCare"/> and the Services built on them.
/// </remarks>
public static class RuleCoverage
{
    /// <summary>Gets who one Rule covers on a day.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="rule">The Rule. It need not be in the snapshot, so Settings can ask about a Rule before it is saved.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The Persons or Households covered, in identifier order. Empty for a retired Rule.</returns>
    public static IReadOnlyList<CoveredSubject> GetCovered(CareSnapshot snapshot, RuleInput rule, DateOnly today) =>
        GetCovered(new CareIndex(snapshot), rule, today);

    /// <summary>Gets who every Rule in the snapshot covers on a day.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>Each Rule's covered Persons or Households, Rules in identifier order.</returns>
    public static IReadOnlyList<CoveredSubject> GetCovered(CareSnapshot snapshot, DateOnly today)
    {
        var index = new CareIndex(snapshot);
        return snapshot.Rules.OrderBy(r => r.Id).SelectMany(rule => GetCovered(index, rule, today)).ToList();
    }

    /// <summary>Gets the active Persons that no Rule covers, directly or through their Household.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="rules">A replacement set of Rules to ask about, or <see langword="null"/> for the snapshot's own. Lets Settings warn before a change is saved.</param>
    /// <returns>The Persons' identifiers, in order. A Person who is deleted or whose Membership status does not count as active is never listed.</returns>
    public static IReadOnlyList<int> Uncovered(CareSnapshot snapshot, DateOnly today, IReadOnlyList<RuleInput>? rules = null) =>
        Uncovered(new CareIndex(snapshot), today, rules ?? snapshot.Rules);

    /// <summary>Says who a change to the Rules would leave Uncovered, and who it would bring under a Rule.</summary>
    /// <param name="snapshot">The church's data, with the Rules as they are now.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="replacementRules">The whole set of Rules as they would be after the change.</param>
    /// <returns>The Persons whose Uncovered status would change.</returns>
    public static RuleChangePreview PreviewChange(CareSnapshot snapshot, DateOnly today, IReadOnlyList<RuleInput> replacementRules)
    {
        var index = new CareIndex(snapshot);
        var now = Uncovered(index, today, snapshot.Rules).ToHashSet();
        var after = Uncovered(index, today, replacementRules).ToHashSet();
        return new RuleChangePreview(after.Except(now).Order().ToList(), now.Except(after).Order().ToList());
    }

    internal static IReadOnlyList<CoveredSubject> GetCovered(CareIndex index, RuleInput rule, DateOnly today)
    {
        if (rule.IsDeleted)
        {
            return [];
        }

        var matchingByHousehold = new Dictionary<int, List<(PersonInput Person, DateOnly Since)>>();
        foreach (var person in index.Snapshot.Persons.Where(p => !p.IsDeleted).OrderBy(p => p.Id))
        {
            if (Match(index, rule, person, today) is { } since)
            {
                if (!matchingByHousehold.TryGetValue(person.HouseholdId, out var list))
                {
                    matchingByHousehold[person.HouseholdId] = list = [];
                }

                list.Add((person, since));
            }
        }

        if (rule.Unit == Unit.Person)
        {
            return matchingByHousehold.Values.SelectMany(l => l)
                .OrderBy(m => m.Person.Id)
                .Select(m => new CoveredSubject(rule.Id, CareSubject.OfPerson(m.Person.Id), Latest(rule.TookEffectOn, m.Since), [m.Person.Id]))
                .ToList();
        }

        // A Household's Covered since is the earliest across its matching Persons: it has been covered since the first of them was.
        return matchingByHousehold
            .OrderBy(h => h.Key)
            .Select(h => new CoveredSubject(
                rule.Id,
                CareSubject.OfHousehold(h.Key),
                Latest(rule.TookEffectOn, h.Value.Min(m => m.Since)),
                h.Value.Select(m => m.Person.Id).ToList()))
            .ToList();
    }

    /// <summary>
    /// Says whether a Person matches a Rule on a day, and since when: the later of the day their Membership status was
    /// set and the earliest start of the in-force Circumstances that bring them under the Rule. The Rule's own effective
    /// date is applied by the caller.
    /// </summary>
    /// <returns>The date, or <see langword="null"/> when the Person does not match.</returns>
    private static DateOnly? Match(CareIndex index, RuleInput rule, PersonInput person, DateOnly day)
    {
        if (!rule.CoveredMembershipStatusIds.Contains(person.MembershipStatusId))
        {
            return null;
        }

        if (rule.CoveredCircumstanceTypeIds.Count == 0)
        {
            return person.MembershipStatusSetOn;
        }

        var starts = index.CircumstancesByPerson[person.Id]
            .Where(c => rule.CoveredCircumstanceTypeIds.Contains(c.CircumstanceTypeId) && CareIndex.InForce(c, day))
            .Select(c => c.StartDate)
            .ToList();
        return starts.Count == 0 ? null : Latest(person.MembershipStatusSetOn, starts.Min());
    }

    private static DateOnly Latest(DateOnly a, DateOnly b) => a >= b ? a : b;

    private static IReadOnlyList<int> Uncovered(CareIndex index, DateOnly today, IReadOnlyList<RuleInput> rules)
    {
        var coveredPersons = new HashSet<int>();
        var coveredHouseholds = new HashSet<int>();
        foreach (var subject in rules.SelectMany(rule => GetCovered(index, rule, today)))
        {
            (subject.Subject.Unit == Unit.Person ? coveredPersons : coveredHouseholds).Add(subject.Subject.Id);
        }

        return index.Snapshot.Persons
            .Where(p => !p.IsDeleted && index.ActiveStatusIds.Contains(p.MembershipStatusId))
            .Where(p => !coveredPersons.Contains(p.Id) && !coveredHouseholds.Contains(p.HouseholdId))
            .Select(p => p.Id)
            .Order()
            .ToList();
    }
}
