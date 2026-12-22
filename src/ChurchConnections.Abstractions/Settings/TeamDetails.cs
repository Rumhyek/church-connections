namespace ChurchConnections.Abstractions.Settings;

/// <summary>A Person named in the Teams section: a Caregiver, a Coordinator or a Person who could be added.</summary>
/// <param name="PersonId">The Person's identifier.</param>
/// <param name="Name">The Person's name as shown in a list: "First Last".</param>
public sealed record TeamPerson(int PersonId, string Name);

/// <summary>One Team as the Teams section reads it, as facts.</summary>
/// <param name="Id">The Team's identifier.</param>
/// <param name="Name">The Team's name.</param>
/// <param name="Type">How the Team works, as the Admin chose it.</param>
/// <param name="Coordinator">The Caregiver who coordinates the Team, or <see langword="null"/> while it has no Caregivers yet.</param>
/// <param name="Caregivers">The Team's Caregivers in the Team's order. The Coordinator is one of them.</param>
/// <param name="RuleCount">How many Rules, not retired, are for the Team.</param>
/// <param name="StandingAssignmentCount">How many Standing assignments the Team holds, whether or not its type is Standing now.</param>
public sealed record TeamDetails(
    int Id,
    string Name,
    TeamType Type,
    TeamPerson? Coordinator,
    IReadOnlyList<TeamPerson> Caregivers,
    int RuleCount,
    int StandingAssignmentCount);
