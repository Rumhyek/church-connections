using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>One configured thing a Rule names: a Membership status, Circumstance type, Kind, Reason or Team.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name.</param>
/// <param name="IsSensitive">Whether it is marked Sensitive. Always <see langword="false"/> for a Membership status, Kind and Team.</param>
/// <param name="IsRetired">Whether it has been retired from its list. A retired one is still named in a Rule's sentence but is not offered.</param>
/// <param name="IsDefault">Whether it is flagged as a starting choice: a Membership status a new Rule starts with, or the default Kind. Never set for the other lists.</param>
public sealed record RuleLookup(int Id, string Name, bool IsSensitive, bool IsRetired, bool IsDefault = false);

/// <summary>
/// The names the Rule editor and sentences need, in the church's order: what a Rule can name, and the Persons and
/// Households a preview names. Retired items are kept so a Rule that still names one can be read.
/// </summary>
/// <param name="MembershipStatuses">The Membership statuses.</param>
/// <param name="CircumstanceTypes">The Circumstance types.</param>
/// <param name="Kinds">The Kinds.</param>
/// <param name="Reasons">The Reasons.</param>
/// <param name="Teams">The Teams.</param>
/// <param name="PersonNames">Each Person's name, by Person.</param>
/// <param name="HouseholdNames">Each Household's name.</param>
public sealed record RuleLookups(
    IReadOnlyList<RuleLookup> MembershipStatuses,
    IReadOnlyList<RuleLookup> CircumstanceTypes,
    IReadOnlyList<RuleLookup> Kinds,
    IReadOnlyList<RuleLookup> Reasons,
    IReadOnlyList<RuleLookup> Teams,
    IReadOnlyDictionary<int, RulePersonName> PersonNames,
    IReadOnlyDictionary<int, string> HouseholdNames)
{
    /// <summary>Names Persons for a list: "First Last", in order of last name, then first name.</summary>
    /// <param name="personIds">The Persons.</param>
    /// <returns>The names in order.</returns>
    public IReadOnlyList<string> PersonNamesInOrder(IEnumerable<int> personIds) => personIds
        .Select(id => (Id: id, Name: PersonNames.TryGetValue(id, out var name) ? name : new RulePersonName("Someone", "")))
        .OrderBy(p => p.Name.Last, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(p => p.Name.First, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(p => p.Id)
        .Select(p => p.Name.Full)
        .ToList();

    /// <summary>Names a Household for a list: "the Last household".</summary>
    /// <param name="householdId">The Household.</param>
    /// <returns>The name.</returns>
    public string HouseholdName(int householdId) => HouseholdNames.TryGetValue(householdId, out var name) ? $"the {name} household" : "a household";
}

/// <summary>A Person's name.</summary>
/// <param name="First">The first name.</param>
/// <param name="Last">The last name.</param>
public sealed record RulePersonName(string First, string Last)
{
    /// <summary>The name as shown in a list: "First Last".</summary>
    public string Full => $"{First} {Last}".Trim();
}

/// <summary>A saved Rule as the Rules section reads it: its draft, the day it took effect, and whether it is retired.</summary>
/// <param name="Draft">The Rule's parts.</param>
/// <param name="TookEffectOn">The day the Rule took effect.</param>
/// <param name="IsRetired">Whether the Rule is retired.</param>
public sealed record SavedRule(RuleDraft Draft, DateOnly TookEffectOn, bool IsRetired);
