namespace ChurchConnections.Abstractions.Settings;

/// <summary>How adding a custom Role ended.</summary>
public enum AddRoleOutcome
{
    /// <summary>The Role was added.</summary>
    Added = 1,

    /// <summary>The name is empty.</summary>
    NameEmpty = 2,

    /// <summary>A Role of that name exists already, in any letter case. This includes the built-in Roles.</summary>
    NameInUse = 3,

    /// <summary>No permission was ticked.</summary>
    NoPermissions = 4,

    /// <summary>A permission a custom Role may not be given was asked for: <see cref="Permission.ChangeSettings"/>.</summary>
    PermissionNotGrantable = 5,
}

/// <summary>The answer to adding a Role.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="RoleId">The new Role, when <see cref="AddRoleOutcome.Added"/>.</param>
public sealed record AddRoleResult(AddRoleOutcome Outcome, int? RoleId = null);

/// <summary>Adds a custom Role. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>AddRoleService</c>.</remarks>
public interface IAddRoleService
{
    /// <summary>Adds the Role. It starts seeing no field that is optional to see, until Privacy says otherwise.</summary>
    /// <param name="name">The Role's name.</param>
    /// <param name="permissions">What the Role may do.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<AddRoleResult> AddAsync(string name, IReadOnlyCollection<Permission> permissions, CancellationToken cancellationToken = default);
}
