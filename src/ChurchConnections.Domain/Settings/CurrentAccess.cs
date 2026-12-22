using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Shell;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Everything Domain needs to know about the Login making the current call, read from the database for that call: its
/// Role and permissions, the Person it is linked to, and the Teams that Person is a Caregiver on and coordinates.
/// </summary>
/// <param name="ChurchId">The Login's church.</param>
/// <param name="LoginId">The Login.</param>
/// <param name="Email">The Login's email.</param>
/// <param name="DisplayName">The linked Person's name, or the email when there is none.</param>
/// <param name="RoleId">The Login's Role.</param>
/// <param name="RoleName">The Role's name.</param>
/// <param name="BuiltInRole">Which built-in Role it is, or <see langword="null"/> for a custom Role.</param>
/// <param name="Permissions">The permissions the Role holds.</param>
/// <param name="PersonId">The linked Person, or <see langword="null"/>.</param>
/// <param name="CaregiverTeamIds">The Teams the linked Person is a Caregiver on.</param>
/// <param name="CoordinatedTeamIds">The Teams the linked Person coordinates.</param>
public sealed record CurrentAccess(
    int ChurchId,
    int LoginId,
    string Email,
    string DisplayName,
    int RoleId,
    string RoleName,
    BuiltInRole? BuiltInRole,
    IReadOnlySet<Permission> Permissions,
    int? PersonId,
    IReadOnlySet<int> CaregiverTeamIds,
    IReadOnlySet<int> CoordinatedTeamIds)
{
    /// <summary>
    /// Whether the caller may log a Connection for anyone at all: an Admin, a Login linked to a Caregiver, or a Team's
    /// Coordinator. A Viewer who is no Caregiver may not, and is offered no way into Log. This is
    /// <see cref="CurrentUser.CanLog"/>, the one definition, which the shell uses to offer the Log verb.
    /// </summary>
    public bool MayLogConnections => ToUser().CanLog;

    /// <summary>
    /// Whether the caller may log a Connection from a row of one Team's list: an Admin, that Team's Coordinator, or a
    /// Login linked to a Caregiver on that Team, for their own. A Caregiver of another Team may not.
    /// </summary>
    /// <param name="teamId">The Team.</param>
    /// <returns><see langword="true"/> if the caller may log from that Team's rows.</returns>
    public bool MayLogOnTeam(int teamId) => CanActForTeam(teamId) || (PersonId is not null && CaregiverTeamIds.Contains(teamId));

    /// <summary>The one rule "an Admin or this Team's Coordinator", for what a Team's Coordinator does: Assignments, Standing assignments, Needs.</summary>
    /// <param name="teamId">The Team.</param>
    /// <returns><see langword="true"/> if the caller may act for the Team.</returns>
    public bool CanActForTeam(int teamId) => ToUser().CanActForTeam(teamId);

    /// <summary>Whether the caller is an Admin or coordinates at least one Team, which is who may raise a Need or change a Circumstance or Preference.</summary>
    public bool CanActForSomeTeam => IsAdmin || CoordinatedTeamIds.Count > 0;

    /// <summary>The caller as the shell sees them, so the rules that live on <see cref="CurrentUser"/> have one definition.</summary>
    /// <returns>The user.</returns>
    public CurrentUser ToUser() => new(
        LoginId, DisplayName, RoleName, IsAdmin, Permissions.Order().ToList(), PersonId,
        CaregiverTeamIds.Order().ToList(), CoordinatedTeamIds.Order().ToList());

    /// <summary>
    /// Whether the Role is the built-in Admin. Only that Role carries the Admin's reach over every Team and over
    /// Settings, Import and Membership status; a custom Role never does, whatever it holds.
    /// </summary>
    public bool IsAdmin => BuiltInRole == Abstractions.Settings.BuiltInRole.Admin;
}
