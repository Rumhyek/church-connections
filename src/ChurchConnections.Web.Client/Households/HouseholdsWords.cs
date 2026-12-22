using ChurchConnections.Abstractions.Households;

namespace ChurchConnections.Web.Client.Households;

/// <summary>
/// The words and small calculations of the Households page. Which Caregiver to suggest, who takes what and how loads
/// even out are the rules module's (through <see cref="IProposeStandingAssignmentsService"/>); this holds only wording,
/// addresses and the arithmetic of a Coordinator unticking a Household in a proposal.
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

    /// <summary>The address of a Person's page, which a Household's name opens because there is no Household page.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>The address.</returns>
    public static string PersonAddress(int personId) => $"/people/{personId}";

    /// <summary>The address of a Team's own screen, which a Committee Team shows as its Care list and a Standing Team as My visits.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>The address.</returns>
    public static string TeamAddress(int teamId) => $"/care-list?team={teamId}";

    /// <summary>
    /// Whether a Household matches typed text: every word of it is somewhere in the Household's name or its first
    /// Person's name, in any case.
    /// </summary>
    /// <param name="household">The Household.</param>
    /// <param name="text">What was typed. Nothing typed matches everything.</param>
    /// <returns>Whether it matches.</returns>
    public static bool Matches(StandingHouseholdEntry household, string? text)
    {
        var words = (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var haystack = $"{household.Name} {household.FirstPersonName}";
        return words.All(word => haystack.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Works out each Caregiver's count before and after a set of moves. Used where the Coordinator has unticked some of
    /// a proposal's Households, so the check step counts only those still ticked.
    /// </summary>
    /// <param name="caregivers">The Caregivers with their counts now, in Team order.</param>
    /// <param name="moves">The moves that would be made.</param>
    /// <returns>A row for each Caregiver in Team order.</returns>
    public static IReadOnlyList<ProposedLoad> LoadsAfter(IReadOnlyList<StandingCaregiver> caregivers, IReadOnlyCollection<ProposedMove> moves) =>
        caregivers.Select(c => new ProposedLoad(
            c.CaregiverId, c.Name, c.HouseholdCount,
            c.HouseholdCount - moves.Count(m => m.FromCaregiverId == c.CaregiverId) + moves.Count(m => m.ToCaregiverId == c.CaregiverId))).ToList();
}
