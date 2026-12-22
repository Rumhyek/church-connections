using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Who is in each set of Persons the Timelines page can look at. Pure: every function takes the snapshot and, where it
/// matters, the day to treat as today, and returns Persons' identifiers in order, each once.
/// </summary>
/// <remarks>
/// A Team's set is built from <see cref="RuleCoverage"/>, so what a Team's Timelines show and what its Care list covers
/// are the same Persons. Used by <c>GetTimelinesService</c> and <c>GetTimelineSetsService</c>, so a chip's count is the
/// number of rows its set gives. Whether the caller may see a set is not decided here.
/// </remarks>
public static class TimelineSetMembers
{
    /// <summary>
    /// Gets the Persons a Team's Rules cover. Under a Household Rule, every member of each covered Household, not only
    /// those who match the Rule.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="teamId">The Team.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The Persons' identifiers, in order.</returns>
    public static IReadOnlyList<int> OfTeam(CareSnapshot snapshot, int teamId, DateOnly today)
    {
        var found = new SortedSet<int>();
        foreach (var rule in snapshot.Rules.Where(r => r.TeamId == teamId))
        {
            foreach (var covered in RuleCoverage.GetCovered(snapshot, rule, today))
            {
                if (covered.Subject.Unit == Unit.Household)
                {
                    found.UnionWith(Members(snapshot, covered.Subject.Id));
                }
                else
                {
                    found.Add(covered.Subject.Id);
                }
            }
        }

        return found.ToList();
    }

    /// <summary>
    /// Gets the members of every Household a Caregiver holds as a Standing assignment, and every single Person they hold
    /// as an exception, on any Team. An assignment that was replaced or removed does not count.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="caregiverId">The Caregiver, a Person.</param>
    /// <returns>The Persons' identifiers, in order.</returns>
    public static IReadOnlyList<int> OfCaregiverStanding(CareSnapshot snapshot, int caregiverId)
    {
        var found = new SortedSet<int>();
        foreach (var assignment in snapshot.StandingAssignments.Where(s => s.CaregiverId == caregiverId && !s.IsDeleted))
        {
            if (assignment.HouseholdId is { } householdId)
            {
                found.UnionWith(Members(snapshot, householdId));
            }
            else if (assignment.PersonId is { } personId && snapshot.Persons.Any(p => p.Id == personId && !p.IsDeleted))
            {
                found.Add(personId);
            }
        }

        return found.ToList();
    }

    /// <summary>Gets the Caregivers who hold at least one Standing assignment.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <returns>The Caregivers' identifiers, in order.</returns>
    public static IReadOnlyList<int> CaregiversHoldingStanding(CareSnapshot snapshot) =>
        snapshot.StandingAssignments.Where(s => !s.IsDeleted).Select(s => s.CaregiverId).Distinct().Order().ToList();

    /// <summary>Gets the members of a Household.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="householdId">The Household.</param>
    /// <returns>The Persons' identifiers, in order.</returns>
    public static IReadOnlyList<int> OfHousehold(CareSnapshot snapshot, int householdId) => Members(snapshot, householdId);

    /// <summary>Gets the Persons who have a Circumstance type in force on a day.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="circumstanceTypeId">The Circumstance type.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The Persons' identifiers, in order.</returns>
    public static IReadOnlyList<int> OfCircumstanceType(CareSnapshot snapshot, int circumstanceTypeId, DateOnly today)
    {
        var present = snapshot.Persons.Where(p => !p.IsDeleted).Select(p => p.Id).ToHashSet();
        return snapshot.Circumstances
            .Where(c => c.CircumstanceTypeId == circumstanceTypeId && CareIndex.InForce(c, today) && present.Contains(c.PersonId))
            .Select(c => c.PersonId).Distinct().Order().ToList();
    }

    /// <summary>Gets every Person whose Membership status counts as active.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <returns>The Persons' identifiers, in order.</returns>
    public static IReadOnlyList<int> Everyone(CareSnapshot snapshot)
    {
        var active = snapshot.MembershipStatuses.Where(s => s.CountsAsActive).Select(s => s.Id).ToHashSet();
        return snapshot.Persons.Where(p => !p.IsDeleted && active.Contains(p.MembershipStatusId)).Select(p => p.Id).Order().ToList();
    }

    private static IReadOnlyList<int> Members(CareSnapshot snapshot, int householdId) =>
        snapshot.Persons.Where(p => p.HouseholdId == householdId && !p.IsDeleted).Select(p => p.Id).Order().ToList();
}
