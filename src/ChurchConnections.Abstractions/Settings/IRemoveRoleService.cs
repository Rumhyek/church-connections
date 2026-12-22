namespace ChurchConnections.Abstractions.Settings;

/// <summary>How removing a Role ended.</summary>
public enum RemoveRoleOutcome
{
    /// <summary>The Role was removed, and the fields it could see in Privacy with it.</summary>
    Removed = 1,

    /// <summary>The Role is built in (Admin or Viewer).</summary>
    BuiltIn = 2,

    /// <summary>A Login still holds the Role.</summary>
    InUse = 3,

    /// <summary>There is no such Role in this church.</summary>
    NotFound = 4,
}

/// <summary>Removes a custom Role no Login holds. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>RemoveRoleService</c>.</remarks>
public interface IRemoveRoleService
{
    /// <summary>Sets the Role aside and removes its field visibility settings.</summary>
    /// <param name="roleId">The Role.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<RemoveRoleOutcome> RemoveAsync(int roleId, CancellationToken cancellationToken = default);
}
