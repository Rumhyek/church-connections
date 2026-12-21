namespace ChurchConnections.Abstractions.Shell;

/// <summary>
/// Says who is using the application, as far as the shell needs to know.
/// </summary>
/// <remarks>
/// Until sign-in exists the host supplies a fixed development implementation that answers as an Admin. The sign-in
/// issue replaces it with the signed-in Login, and nothing that calls this interface changes.
/// </remarks>
public interface IGetCurrentUserService
{
    /// <summary>Gets the person making the current request.</summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>What the shell may show this person.</returns>
    Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default);
}
