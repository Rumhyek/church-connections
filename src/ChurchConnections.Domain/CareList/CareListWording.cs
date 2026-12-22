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
