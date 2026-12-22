namespace ChurchConnections.Abstractions.Households;

/// <summary>One Household's Standing assignment changing hands.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="ExpectedCaregiverId">Who the caller believes holds it now, or <see langword="null"/> for no Caregiver yet. If someone else has changed it since, the whole change is refused.</param>
/// <param name="NewCaregiverId">Who should hold it, or <see langword="null"/> for no Caregiver.</param>
public sealed record StandingChange(int HouseholdId, int? ExpectedCaregiverId, int? NewCaregiverId);

/// <summary>How a request to change Standing assignments ended.</summary>
public enum StandingChangeOutcome
{
    /// <summary>Every change was made.</summary>
    Applied = 1,

    /// <summary>At least one Household is no longer held by the Caregiver expected, so someone else changed it. Nothing was changed.</summary>
    NotAsExpected = 2,

    /// <summary>A Household is not one the Team's Rules cover, or a new Caregiver is not on the Team. Nothing was changed.</summary>
    NotOnTeam = 3,
}

/// <summary>The result of a request to change Standing assignments.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="Previous">
/// When applied: a change for each Household that changed, each putting it back as it was (the Caregiver expected is the
/// one it was given, the new one is who held it before, or none). Passing it to the Service again is Undo. Empty otherwise.
/// </param>
/// <param name="HouseholdIdsNotAsExpected">When not as expected: the Households someone else has changed. Empty otherwise.</param>
public sealed record StandingChangeResult(
    StandingChangeOutcome Outcome,
    IReadOnlyList<StandingChange> Previous,
    IReadOnlyList<int> HouseholdIdsNotAsExpected);

/// <summary>
/// Changes who holds Households on a Standing Team, all or nothing. Moving a Household changes only who holds it: its
/// Connections, due date and state are untouched. Only the Team's Coordinator and Admins may call it. Every change is
/// audited. Implemented in Domain by <c>ChangeStandingAssignmentsService</c>.
/// </summary>
public interface IChangeStandingAssignmentsService
{
    /// <summary>Applies the changes, or none of them.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="changes">The changes, each for a different Household. One that changes nothing is skipped.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended, and when applied what undoes it.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    /// <exception cref="ArgumentException">Two changes name the same Household.</exception>
    Task<StandingChangeResult> ChangeAsync(int teamId, IReadOnlyList<StandingChange> changes, CancellationToken cancellationToken = default);
}
