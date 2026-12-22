using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// One Team on the chooser at Plan, Care list: who it is, how many of each state it holds, and how many due rows have no
/// one going. The Team's type decides where the card leads: a Committee Team to its Care list, a Standing Team to My visits.
/// </summary>
/// <param name="TeamId">The Team's identifier.</param>
/// <param name="Name">The Team's name.</param>
/// <param name="Type">The Team type, which is the Team's own setting and never worked out from its Rules.</param>
/// <param name="CoordinatorName">The Coordinator's name, or <see langword="null"/> while the Team has none.</param>
/// <param name="CaregiverCount">How many Caregivers the Team has.</param>
/// <param name="IsCoordinator">Whether the signed-in user is the Team's Coordinator.</param>
/// <param name="IsCaregiver">Whether the signed-in user is a Caregiver on the Team. A Coordinator is always one too.</param>
/// <param name="NeedCount">Open Needs of the Team.</param>
/// <param name="OverdueCount">Rows that are Overdue.</param>
/// <param name="DueSoonCount">Rows that are Due soon.</param>
/// <param name="CurrentCount">Rows that are Current.</param>
/// <param name="NoOneGoingCount">
/// What waits for a decision, the same number Home shows. In a Committee Team: Need, Overdue and Due soon rows with no
/// Assignment (Current rows are never counted). In a Standing Team: Households with no Caregiver yet, due or not, each
/// counted once, with a Need standing for its Household when nothing else does.
/// </param>
public sealed record CareListTeamCard(
    int TeamId,
    string Name,
    TeamType Type,
    string? CoordinatorName,
    int CaregiverCount,
    bool IsCoordinator,
    bool IsCaregiver,
    int NeedCount,
    int OverdueCount,
    int DueSoonCount,
    int CurrentCount,
    int NoOneGoingCount)
{
    /// <summary>Whether the Team is one of "Your Teams": the user coordinates it or is a Caregiver on it.</summary>
    public bool IsYours => IsCoordinator || IsCaregiver;
}

/// <summary>
/// The Team chooser. Within each list the Team needing the most attention is first: Needs plus Overdue, then rows with
/// no one going, then Due soon, then the Team's place in Settings.
/// </summary>
/// <param name="YourTeams">Teams the signed-in user coordinates or is a Caregiver on.</param>
/// <param name="OtherTeams">Every other Team. A user may read these Care lists but not make Assignments on them.</param>
public sealed record CareListTeamChooser(IReadOnlyList<CareListTeamCard> YourTeams, IReadOnlyList<CareListTeamCard> OtherTeams);
