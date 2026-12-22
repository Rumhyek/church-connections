using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.People;

namespace ChurchConnections.Web.Client.Households;

/// <summary>
/// The words and small calculations of the Households page. Which Caregiver to suggest, who takes what and how loads
/// even out are the rules module's (through <see cref="IProposeStandingAssignmentsService"/>); this holds only wording,
/// addresses and the name match of the Households list.
/// </summary>
public static class HouseholdsWords
{
    /// <summary>The name shown for the Households that have no Caregiver yet.</summary>
    public const string NoCaregiverYet = "No Caregiver yet";

    /// <summary>Counts Households in words.</summary>
    /// <param name="count">How many.</param>
    /// <returns>"1 Household" or "3 Households".</returns>
    public static string Households(int count) => count == 1 ? "1 Household" : $"{count} Households";

    /// <summary>Says how a count changes.</summary>
    /// <param name="change">After minus before.</param>
    /// <returns>"3 more", "12 fewer" or "no change".</returns>
    public static string ChangeText(int change) => change > 0 ? $"{change} more" : change < 0 ? $"{-change} fewer" : "no change";

    /// <summary>
    /// Whether a Household matches typed text: every word of it is somewhere in the Household's name or its first
    /// Person's name, in any case (<see cref="PersonNameWords"/>, the rule every name search uses).
    /// </summary>
    /// <param name="household">The Household.</param>
    /// <param name="text">What was typed. Nothing typed matches everything.</param>
    /// <returns>Whether it matches.</returns>
    public static bool Matches(StandingHouseholdEntry household, string? text) =>
        PersonNameWords.Matches($"{household.Name} {household.FirstPersonName}", text);
}
