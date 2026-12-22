using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Households;

/// <summary>What the Households Services know about one Household of a Standing Team besides who holds it.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="Name">The Household's name.</param>
/// <param name="FirstPersonId">Its first Person, or <see langword="null"/> when none is left.</param>
/// <param name="FirstPersonName">The first Person's full name, empty when none is left.</param>
/// <param name="Address">The address, or <see langword="null"/>.</param>
/// <param name="SortName">What puts Households in name order: the Household's name, then the first Person's first name.</param>
public sealed record HouseholdFacts(int HouseholdId, string Name, int? FirstPersonId, string FirstPersonName, string? Address, string SortName)
{
    /// <summary>The Household as the rules module's plan functions place it.</summary>
    public PlanHousehold ToPlan() => new(HouseholdId, SortName);
}

/// <summary>
/// A Standing Team as the Households Services read it: its Caregivers in Team order, every Household its Rules cover
/// with who holds it, the facts about each, and what the rules module's plan functions take. Loaded by
/// <see cref="ILoadStandingTeamProcessor"/>.
/// </summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="CoordinatorId">The Team's Coordinator, or <see langword="null"/>.</param>
/// <param name="CaregiverIds">The Team's Caregivers in Team order.</param>
/// <param name="Rows">Each Household the Team's Rules cover and who holds it, in Household identifier order.</param>
/// <param name="Households">The facts about each of those Households, by identifier.</param>
/// <param name="PersonNames">Full names of the Team's Caregivers, Coordinator, the holders and the first Persons, by identifier.</param>
public sealed record StandingTeam(
    int TeamId,
    string TeamName,
    int? CoordinatorId,
    IReadOnlyList<int> CaregiverIds,
    IReadOnlyList<StandingHouseholdRow> Rows,
    IReadOnlyDictionary<int, HouseholdFacts> Households,
    IReadOnlyDictionary<int, string> PersonNames)
{
    /// <summary>Who holds what, for the plan functions. A Household held by someone no longer on the Team counts for nobody.</summary>
    public StandingHolds Holds => new(
        CaregiverIds,
        CaregiverIds.ToDictionary(
            id => id,
            id => (IReadOnlyList<PlanHousehold>)Rows.Where(r => r.CaregiverId == id).Select(r => Households[r.HouseholdId].ToPlan()).ToList()));

    /// <summary>A Person's full name, or "Someone" for one that is not known.</summary>
    public string NameOf(int personId) => PersonNames.GetValueOrDefault(personId, "Someone");

    /// <summary>The Households that have no Caregiver yet.</summary>
    public IReadOnlyList<StandingHouseholdRow> Waiting => Rows.Where(r => r.CaregiverId is null).ToList();
}
