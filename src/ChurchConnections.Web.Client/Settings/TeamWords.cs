using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Settings;

/// <summary>The words the Teams section uses for a Team type and for the pages a Team links to.</summary>
public static class TeamWords
{
    /// <summary>The two Team types in the order the form offers them.</summary>
    public static IReadOnlyList<TeamType> Types { get; } = [TeamType.Committee, TeamType.Standing];

    /// <summary>The name of a Team type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>"Committee" or "Standing".</returns>
    public static string Label(TeamType type) => type == TeamType.Standing ? "Standing" : "Committee";

    /// <summary>One sentence on what a Team type means, from docs/workflows.md.</summary>
    /// <param name="type">The type.</param>
    /// <returns>What the type does.</returns>
    public static string Meaning(TeamType type) => type == TeamType.Standing
        ? "Each Caregiver keeps their own Households. Each works from My visits."
        : "The Team decides who goes each time. It plans from the Care list.";

    /// <summary>The address of a Team's Households page, where its Standing assignments are made.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns>The address.</returns>
    public static string HouseholdsAddress(int teamId) => $"/care-list/households?team={teamId}";
}
