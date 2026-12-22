namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>
/// Where the Log form starts from: nothing, a Person, a row of a Care list, a Need, or a Connection to correct. It is
/// what every link to Log carries, so Domain gives the same pre-fill however the user arrived.
/// </summary>
/// <remarks>
/// Pages build the address of a link to Log from one of these with <c>LogLink</c> in the Web.Client project. A Need or a
/// Connection names its own Person, so only a Person on a Rule's row needs <paramref name="PersonId"/> as well.
/// </remarks>
/// <param name="PersonId">The Visitee to start with, or <see langword="null"/>. For a row under a Household Rule, any Person of that Household.</param>
/// <param name="RuleId">The Rule of the Care list row the user came from, or <see langword="null"/>.</param>
/// <param name="NeedId">The Need the user came from, or <see langword="null"/>. It gives the Person.</param>
/// <param name="ConnectionId">The Connection to correct, or <see langword="null"/>. It gives everything.</param>
/// <param name="HouseholdId">A Household whose row the user came from, or <see langword="null"/>. With <paramref name="RuleId"/> and no <paramref name="PersonId"/> the Visitee is the Household's first Person.</param>
public sealed record LogStart(int? PersonId = null, int? RuleId = null, int? NeedId = null, int? ConnectionId = null, int? HouseholdId = null)
{
    /// <summary>Nothing chosen yet: the form opens on the search.</summary>
    public static LogStart Empty { get; } = new();

    /// <summary>Starts from a Person, for example from their page.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>The starting point.</returns>
    public static LogStart ForPerson(int personId) => new(PersonId: personId);

    /// <summary>Starts from a Care list row under a Rule.</summary>
    /// <param name="personId">The Person on the row, or for a Household row any Person of the Household.</param>
    /// <param name="ruleId">The Rule.</param>
    /// <returns>The starting point.</returns>
    public static LogStart ForRow(int personId, int ruleId) => new(PersonId: personId, RuleId: ruleId);

    /// <summary>Starts from a Care list row of a Household under a Household Rule, with no Person chosen.</summary>
    /// <param name="householdId">The Household.</param>
    /// <param name="ruleId">The Rule.</param>
    /// <returns>The starting point.</returns>
    public static LogStart ForHouseholdRow(int householdId, int ruleId) => new(RuleId: ruleId, HouseholdId: householdId);

    /// <summary>Starts from a Need.</summary>
    /// <param name="needId">The Need.</param>
    /// <returns>The starting point.</returns>
    public static LogStart ForNeed(int needId) => new(NeedId: needId);

    /// <summary>Starts from a Connection that is to be corrected.</summary>
    /// <param name="connectionId">The Connection.</param>
    /// <returns>The starting point.</returns>
    public static LogStart ForConnection(int connectionId) => new(ConnectionId: connectionId);
}
