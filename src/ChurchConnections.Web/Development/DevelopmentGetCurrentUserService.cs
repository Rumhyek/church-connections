using ChurchConnections.Abstractions.Shell;

namespace ChurchConnections.Web.Development;

/// <summary>
/// A fixed stand-in for sign-in that answers as an Admin, so the shell shows everything while no one can sign in yet.
/// </summary>
/// <remarks>
/// The sign-in issue replaces this implementation of <see cref="IGetCurrentUserService"/> with one that reads the
/// signed-in Login. The shell does not change.
/// </remarks>
public sealed class DevelopmentGetCurrentUserService : IGetCurrentUserService
{
    /// <inheritdoc />
    public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new CurrentUser(CanSeeInsights: true, CanSeeSettings: true));
}
