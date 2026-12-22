namespace ChurchConnections.Abstractions.Settings;

/// <summary>One Login in the Logins and Roles section.</summary>
/// <param name="LoginId">The Login's identifier.</param>
/// <param name="PersonId">The Person the Login is linked to, or <see langword="null"/>.</param>
/// <param name="PersonName">The linked Person's display name, or <see langword="null"/> when none is linked.</param>
/// <param name="Email">The email address the Login signs in with. It is the Login's own, not the Person's email from the Source system.</param>
/// <param name="RoleId">The Login's Role.</param>
/// <param name="RoleName">The name of the Login's Role.</param>
/// <param name="LastSignedInOn">The date the Login last signed in, or <see langword="null"/> for an invitation nobody has used.</param>
/// <param name="IsInvitation">Whether nobody has signed in with the Login yet.</param>
/// <param name="IsOnlyAdmin">Whether this is the only Admin who has signed in, so its Role is fixed and it cannot be removed. An unused invitation to the Admin Role is not another Admin.</param>
public sealed record LoginRow(
    int LoginId,
    int? PersonId,
    string? PersonName,
    string Email,
    int RoleId,
    string RoleName,
    DateOnly? LastSignedInOn,
    bool IsInvitation,
    bool IsOnlyAdmin);

/// <summary>One Role in the Logins and Roles section.</summary>
/// <param name="RoleId">The Role's identifier.</param>
/// <param name="Name">The Role's name.</param>
/// <param name="IsCustom">Whether the church added the Role. A built-in Role cannot be changed or removed.</param>
/// <param name="Permissions">What the Role may do, in the order the permissions are listed.</param>
/// <param name="Sentence">What the Role may do as one plain sentence, for example "See Care lists and see Timelines."</param>
/// <param name="LoginCount">How many Logins hold the Role.</param>
public sealed record RoleRow(
    int RoleId,
    string Name,
    bool IsCustom,
    IReadOnlyList<Permission> Permissions,
    string Sentence,
    int LoginCount)
{
    /// <summary>Whether the Role can be removed: a custom Role no Login holds.</summary>
    public bool CanRemove => IsCustom && LoginCount == 0;
}

/// <summary>The whole Logins and Roles section, read in one go.</summary>
/// <param name="Logins">Every Login that is not removed, with unused invitations included.</param>
/// <param name="Roles">Every Role, the built-in ones first.</param>
/// <param name="GrantablePermissions">What a custom Role may be given. Never <see cref="Permission.ChangeSettings"/>.</param>
public sealed record LoginsAndRoles(
    IReadOnlyList<LoginRow> Logins,
    IReadOnlyList<RoleRow> Roles,
    IReadOnlyList<Permission> GrantablePermissions);

/// <summary>Reads the Logins and Roles section. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>GetLoginsAndRolesService</c>.</remarks>
public interface IGetLoginsAndRolesService
{
    /// <summary>Gets every Login and Role of the church.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The section.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<LoginsAndRoles> GetAsync(CancellationToken cancellationToken = default);
}
