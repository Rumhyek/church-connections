using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.CareList;

/// <summary>
/// The words the Care list Services put on what the rules module decides. The module never words anything: it returns a
/// fixed <see cref="SuggestionReason"/> and a Rule's parts, and this turns them into the text a page shows.
/// </summary>
internal static class CareListWording
{
    /// <summary>The reason for a Suggestion, written to follow "Send [name]".</summary>
    /// <param name="reason">The module's reason.</param>
    /// <returns>The reason in words.</returns>
    public static string Reason(SuggestionReason reason) => reason switch
    {
        SuggestionReason.NamedPreference => "asked for by name",
        SuggestionReason.WentLastTimeAndPrefersFamiliar => "went last time, and a familiar Caregiver is preferred",
        SuggestionReason.HasNotBeenAndPrefersDifferent => "has not been yet, and different people are preferred",
        SuggestionReason.HasNotBeenRecentlyAndPrefersDifferent => "has not been lately, and different people are preferred",
        SuggestionReason.WentLastTime => "went last time",
        SuggestionReason.TurnInSmallSet => "their turn in the small set",
        SuggestionReason.HasNotBeen => "has not been yet",
        SuggestionReason.HasNotBeenRecently => "has not been lately",
        SuggestionReason.LightestLoad => "holds the least",
        SuggestionReason.FewestHouseholds => "holds the fewest Households",
        _ => "suggested",
    };

    /// <summary>A Rule as the one sentence of the glossary: who should receive what, from whom, in which Team, how often.</summary>
    /// <param name="unit">Whether the Rule targets Persons or Households.</param>
    /// <param name="kindNames">The Kinds it accepts, in order.</param>
    /// <param name="continuity">Who should go.</param>
    /// <param name="teamName">The Team's name.</param>
    /// <param name="intervalDays">The Interval in days.</param>
    /// <returns>The sentence.</returns>
    public static string RuleSentence(Unit unit, IReadOnlyList<string> kindNames, Continuity continuity, string teamName, int intervalDays) =>
        $"{(unit == Unit.Household ? "Households" : "Persons")} should receive {Join(kindNames)} from {Who(continuity)} in {teamName} every {Interval(intervalDays)}.";

    private static string Join(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "a Connection",
        1 => $"a {names[0]}",
        _ => "a " + string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1],
    };

    private static string Who(Continuity continuity) => continuity switch
    {
        Continuity.SameCaregiver => "the same Caregiver",
        Continuity.SmallSet => "a small set of Caregivers",
        Continuity.Rotate => "a different Caregiver each time",
        _ => "any Caregiver",
    };

    private static string Interval(int days) => days switch
    {
        7 => "week",
        30 => "month",
        365 => "year",
        _ when days % 365 == 0 => $"{days / 365} years",
        _ when days % 30 == 0 => $"{days / 30} months",
        _ when days % 7 == 0 => $"{days / 7} weeks",
        _ => $"{days} days",
    };

    /// <summary>A Person's name as the Care list shows it.</summary>
    /// <param name="firstName">First name.</param>
    /// <param name="lastName">Last name.</param>
    /// <returns>The full name.</returns>
    public static string FullName(string firstName, string lastName) => $"{firstName} {lastName}";

    /// <summary>Two letters for a Person, for the agenda.</summary>
    /// <param name="firstName">First name.</param>
    /// <param name="lastName">Last name.</param>
    /// <returns>The initials.</returns>
    public static string Initials(string firstName, string lastName) =>
        (firstName[..Math.Min(1, firstName.Length)] + lastName[..Math.Min(1, lastName.Length)]).ToUpperInvariant();
}
