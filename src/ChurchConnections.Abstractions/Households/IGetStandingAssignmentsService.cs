namespace ChurchConnections.Abstractions.Households;

/// <summary>A Caregiver of a Standing Team and how many Households they hold. A count to read, never a rank.</summary>
/// <param name="CaregiverId">The Caregiver.</param>
/// <param name="Name">Their full name.</param>
/// <param name="HouseholdCount">How many Households the Team's Rules cover that they hold.</param>
public sealed record StandingCaregiver(int CaregiverId, string Name, int HouseholdCount);

/// <summary>A Household a Standing Team's Rules cover, with who holds it.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="Name">The Household's name, usually the family name.</param>
/// <param name="FirstPersonId">The first Person of the Household, whose page the Household's name opens (there is no Household page), or <see langword="null"/> for a Household with no Person left.</param>
/// <param name="FirstPersonName">The first Person's full name, which tells two Households of one name apart.</param>
/// <param name="Address">The Household's address, or <see langword="null"/> when none is held.</param>
/// <param name="CaregiverId">The Caregiver who holds it, or <see langword="null"/> when it has no Caregiver yet.</param>
/// <param name="CaregiverName">That Caregiver's full name, or <see langword="null"/> when it has none.</param>
/// <param name="LastConnectionDate">The day of the latest Connection that counted toward any of the Team's Rules for it, or <see langword="null"/> when none has.</param>
public sealed record StandingHouseholdEntry(
    int HouseholdId,
    string Name,
    int? FirstPersonId,
    string FirstPersonName,
    string? Address,
    int? CaregiverId,
    string? CaregiverName,
    DateOnly? LastConnectionDate);

/// <summary>Everything the Households page shows about one Standing Team.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="CoordinatorId">The Team's Coordinator, or <see langword="null"/> while it has none.</param>
/// <param name="CoordinatorName">The Coordinator's full name, or <see langword="null"/> while the Team has none.</param>
/// <param name="Caregivers">Every Caregiver of the Team in the Team's order.</param>
/// <param name="NoCaregiverCount">How many Households the Team's Rules cover that have no Caregiver yet.</param>
/// <param name="Households">Every Household the Team's Rules cover, in name order: the Household's name, then its first Person's first name.</param>
public sealed record StandingAssignments(
    int TeamId,
    string TeamName,
    int? CoordinatorId,
    string? CoordinatorName,
    IReadOnlyList<StandingCaregiver> Caregivers,
    int NoCaregiverCount,
    IReadOnlyList<StandingHouseholdEntry> Households);

/// <summary>
/// Gets the Households page of a Standing Team: who holds how many Households, how many have no Caregiver yet, and every
/// Household with its Caregiver. Only the Team's Coordinator and Admins may ask: the Coordinator is the position on the
/// Team and not a Role, so a Viewer who coordinates the Team may, and the Coordinator of another Team may not. It writes
/// nothing. Implemented in Domain by <c>GetStandingAssignmentsService</c>.
/// </summary>
public interface IGetStandingAssignmentsService
{
    /// <summary>Gets the page.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The page.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    Task<StandingAssignments> GetAsync(int teamId, CancellationToken cancellationToken = default);
}
