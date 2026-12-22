namespace ChurchConnections.Abstractions.Settings;

/// <summary>A Team as the form edits it.</summary>
/// <param name="Id">The Team's identifier, or <see langword="null"/> for a new Team.</param>
/// <param name="Name">The Team's name.</param>
/// <param name="Type">How the Team works.</param>
/// <param name="CoordinatorId">The Person who coordinates it, who must be one of <paramref name="CaregiverIds"/>. When the Team has no Coordinator yet and Caregivers are being added, the first of them becomes Coordinator if this is empty.</param>
/// <param name="CaregiverIds">The Team's Caregivers, in the Team's order.</param>
public sealed record TeamDraft(int? Id, string Name, TeamType Type, int? CoordinatorId, IReadOnlyList<int> CaregiverIds);

/// <summary>The outcome of saving a Team.</summary>
/// <param name="TeamId">The Team's identifier, or <see langword="null"/> when nothing was saved.</param>
/// <param name="Problems">Plain sentences the form shows, one for each reason the Team was not saved. Empty when it was.</param>
public sealed record SaveTeamResult(int? TeamId, IReadOnlyList<string> Problems)
{
    /// <summary>Whether the Team was saved.</summary>
    public bool IsSaved => Problems.Count == 0;
}

/// <summary>Validates and saves a new or changed Team. Admin only. The only way a Coordinator is set.</summary>
/// <remarks>
/// Implemented in Domain by <c>SaveTeamService</c>. Changing the Team type changes that one value and deletes nothing, so
/// Standing assignments are kept while the Team is a Committee and return when it is Standing again. A Caregiver who is
/// removed keeps their past Connections. Who is Coordinator takes effect when this saves, because every check reads the
/// Team's current Coordinator.
/// </remarks>
public interface ISaveTeamService
{
    /// <summary>Saves a Team.</summary>
    /// <param name="draft">The Team as edited.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Team's identifier, or the problems that stopped it: no name, a name another Team has (in any case), a Coordinator who is not a Caregiver, no Coordinator for a Team that has one, or the Coordinator removed.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveTeamResult> SaveAsync(TeamDraft draft, CancellationToken cancellationToken = default);
}
