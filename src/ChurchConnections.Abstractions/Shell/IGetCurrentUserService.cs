namespace ChurchConnections.Abstractions.Shell;

/// <summary>
/// Says who is using the application and what they are allowed to be offered: the shell uses it for Insights and
/// Settings, and pages use it to decide which Team's actions to offer.
/// </summary>
/// <remarks>
/// Implemented in Domain by <c>GetCurrentUserService</c>, from the signed-in Login. What it says is for layout only: every
/// Service checks again inside Domain, so a component hiding something is never the control.
/// </remarks>
public interface IGetCurrentUserService
{
    /// <summary>Gets the person making the current call.</summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The person, with their Role, Teams and permissions as they are now.</returns>
    /// <exception cref="Settings.NotPermittedException">There is no current Login, or it has been removed.</exception>
    Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default);
}
