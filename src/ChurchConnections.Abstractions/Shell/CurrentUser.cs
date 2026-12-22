using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Shell;

/// <summary>
/// What interactive components may know about the person using them. Read afresh at each call, so a change an Admin
/// makes in Settings (a Role, a Team's Coordinator) applies at the next call with no new sign-in.
/// </summary>
/// <param name="LoginId">The Login's identifier.</param>
/// <param name="DisplayName">What to call the person: their name if the Login is linked to a Person, otherwise their email.</param>
/// <param name="RoleName">The Role's name.</param>
/// <param name="IsAdmin">Whether the Role is the built-in Admin, which does everything on every Team.</param>
/// <param name="Permissions">The permissions the Role holds.</param>
/// <param name="PersonId">The Person the Login is linked to, or <see langword="null"/>.</param>
/// <param name="CaregiverTeamIds">The Teams the linked Person is a Caregiver on. Empty with no linked Person.</param>
/// <param name="CoordinatedTeamIds">The Teams the linked Person coordinates. Empty with no linked Person.</param>
public sealed record CurrentUser(
    int LoginId,
    string DisplayName,
    string RoleName,
    bool IsAdmin,
    IReadOnlyList<Permission> Permissions,
    int? PersonId,
    IReadOnlyList<int> CaregiverTeamIds,
    IReadOnlyList<int> CoordinatedTeamIds)
{
    /// <summary>Whether the Role holds See Insights, so the Insights choice is shown under Plan.</summary>
    public bool CanSeeInsights => Permissions.Contains(Permission.SeeInsights);

    /// <summary>
    /// Whether to offer the Log verb: the person is an Admin, a Caregiver with a Login, or a Team's Coordinator. A Viewer who
    /// is none of these has no way into Log.
    /// </summary>
    public bool CanLog => IsAdmin || (PersonId is not null && CaregiverTeamIds.Count > 0) || CoordinatedTeamIds.Count > 0;

    /// <summary>Whether the person may open Settings, so the Settings link is shown. Only an Admin may.</summary>
    public bool CanSeeSettings => Permissions.Contains(Permission.ChangeSettings);

    /// <summary>Whether the Role holds the permission.</summary>
    /// <param name="permission">The permission.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool Has(Permission permission) => Permissions.Contains(permission);

    /// <summary>
    /// Whether to offer the Team actions (make an Assignment, set a Standing assignment, raise or close a Need) on a
    /// Team: the person is an Admin or coordinates it.
    /// </summary>
    /// <param name="teamId">The Team.</param>
    /// <returns><see langword="true"/> if the Team's actions are the person's.</returns>
    public bool CanActForTeam(int teamId) => IsAdmin || CoordinatedTeamIds.Contains(teamId);

    /// <summary>What the shell shows while it does not yet know: nothing beyond Home.</summary>
    public static CurrentUser None { get; } = new(0, "", "", false, [], null, [], []);
}
