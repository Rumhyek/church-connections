namespace ChurchConnections.Abstractions.Settings;

/// <summary>How changing a Login's Role ended.</summary>
public enum ChangeLoginRoleOutcome
{
    /// <summary>The Role was changed.</summary>
    Changed = 1,

    /// <summary>The Login is the last Admin, so it keeps the Admin Role.</summary>
    LastAdmin = 2,

    /// <summary>There is no such Login or Role in this church.</summary>
    NotFound = 3,
}

/// <summary>Gives a Login a different Role. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>ChangeLoginRoleService</c>.</remarks>
public interface IChangeLoginRoleService
{
    /// <summary>Changes the Role. Refuses to demote the last Admin.</summary>
    /// <param name="loginId">The Login.</param>
    /// <param name="roleId">The new Role.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<ChangeLoginRoleOutcome> ChangeAsync(int loginId, int roleId, CancellationToken cancellationToken = default);
}
